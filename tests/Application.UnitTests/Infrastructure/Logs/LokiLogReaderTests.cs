using System.Net;
using System.Text;
using System.Web;
using Application.Abstractions.Logs;
using Domain.Common;
using FluentAssertions;
using Infrastructure.Logs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UnitTests.Infrastructure.Logs;

public sealed class LokiLogReaderTests
{
    private const string EmptyResponse = """{"status":"success","data":{"resultType":"streams","result":[]}}""";

    private static readonly DateTimeOffset From = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = new(2026, 12, 1, 11, 0, 0, TimeSpan.Zero);

    private static readonly Dictionary<string, string?> ValidSettings = new()
    {
        ["LOKI_URL"] = "https://logs-prod-test.grafana.net",
        ["LOKI_USER"] = "12345",
        ["LOKI_TOKEN"] = "glc_test-token",
        ["LOKI_SERVICE_NAME"] = "checkinnow"
    };

    private static LokiLogReader CreateReader(FakeHttpMessageHandler handler, Dictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings ?? ValidSettings).Build();
        return new LokiLogReader(new HttpClient(handler), configuration, NullLogger<LokiLogReader>.Instance);
    }

    private static LogSearch Search(string? level = null, string? text = null, int limit = 100) =>
        new(From, To, level, text, limit);

    [Fact]
    public async Task ReadAsync_Should_Call_Loki_Query_Range_Endpoint()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, EmptyResponse);
        var reader = CreateReader(handler);

        // Act
        await reader.ReadAsync(Search(), TestContext.Current.CancellationToken);

        // Assert
        handler.Request!.Method.Should().Be(HttpMethod.Get);
        handler.Request.RequestUri!.GetLeftPart(UriPartial.Path)
            .Should().Be("https://logs-prod-test.grafana.net/loki/api/v1/query_range");
    }

    [Fact]
    public async Task ReadAsync_Should_Use_Basic_Auth_With_User_And_Token()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, EmptyResponse);
        var reader = CreateReader(handler);

        // Act
        await reader.ReadAsync(Search(), TestContext.Current.CancellationToken);

        // Assert
        var expected = Convert.ToBase64String(Encoding.UTF8.GetBytes("12345:glc_test-token"));
        handler.Request!.Headers.Authorization!.Scheme.Should().Be("Basic");
        handler.Request.Headers.Authorization.Parameter.Should().Be(expected);
    }

    [Fact]
    public async Task ReadAsync_Should_Query_By_Loki_Service_Name()
    {
        // Arrange
        var settings = new Dictionary<string, string?>(ValidSettings) { ["LOKI_SERVICE_NAME"] = "checkinnow-api" };
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, EmptyResponse);
        var reader = CreateReader(handler, settings);

        // Act
        await reader.ReadAsync(Search(), TestContext.Current.CancellationToken);

        // Assert
        QueryParameter(handler, "query").Should().Be("{service_name=`checkinnow-api`}");
    }

    [Fact]
    public async Task ReadAsync_Should_Add_Level_And_Text_Filters()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, EmptyResponse);
        var reader = CreateReader(handler);

        // Act
        await reader.ReadAsync(Search("error", "timeout"), TestContext.Current.CancellationToken);

        // Assert
        QueryParameter(handler, "query")
            .Should().Be("{service_name=`checkinnow`} | detected_level=`error` |= `timeout`");
    }

    [Fact]
    public async Task ReadAsync_Should_Pass_Quotes_And_Backslashes_As_Is_In_Raw_String()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, EmptyResponse);
        var reader = CreateReader(handler);

        // Act
        await reader.ReadAsync(Search(text: """say "hi" \ now"""), TestContext.Current.CancellationToken);

        // Assert
        QueryParameter(handler, "query")
            .Should().Be("""{service_name=`checkinnow`} |= `say "hi" \ now`""");
    }

    [Fact]
    public async Task ReadAsync_Should_Send_Time_Range_In_Nanoseconds_And_Limit()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, EmptyResponse);
        var reader = CreateReader(handler);

        // Act
        await reader.ReadAsync(Search(limit: 50), TestContext.Current.CancellationToken);

        // Assert
        QueryParameter(handler, "start").Should().Be((From.ToUnixTimeMilliseconds() * 1_000_000L).ToString());
        QueryParameter(handler, "end").Should().Be((To.ToUnixTimeMilliseconds() * 1_000_000L).ToString());
        QueryParameter(handler, "limit").Should().Be("50");
        QueryParameter(handler, "direction").Should().Be("backward");
    }

    [Fact]
    public async Task ReadAsync_Should_Map_Streams_To_Entries_Newest_First()
    {
        // Arrange
        var older = To.AddMinutes(-30);
        var newer = To.AddMinutes(-10);
        var response = $$$"""
            {"status":"success","data":{"resultType":"streams","result":[
              {"stream":{"detected_level":"info","SourceContext":"Api.Program"},
               "values":[["{{{Nanoseconds(older)}}}","Started"]]},
              {"stream":{"detected_level":"error","SourceContext":"Api.Handler","trace_id":"abc123"},
               "values":[["{{{Nanoseconds(newer)}}}","Failed"]]}
            ]}}
            """;
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, response);
        var reader = CreateReader(handler);

        // Act
        var result = await reader.ReadAsync(Search(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Equal(
            new LogEntry(newer, "error", "Failed", "Api.Handler", "abc123"),
            new LogEntry(older, "info", "Started", "Api.Program", null));
    }

    [Fact]
    public async Task ReadAsync_Should_Use_Unknown_Level_When_Stream_Has_None()
    {
        // Arrange
        var response = $$$"""
            {"status":"success","data":{"result":[
              {"stream":{"service_name":"checkinnow"},"values":[["{{{Nanoseconds(From)}}}","Hello"]]}
            ]}}
            """;
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, response);
        var reader = CreateReader(handler);

        // Act
        var result = await reader.ReadAsync(Search(), TestContext.Current.CancellationToken);

        // Assert
        result.Value.Should().ContainSingle().Which.Level.Should().Be("unknown");
    }

    [Fact]
    public async Task ReadAsync_Should_Return_Empty_List_When_Loki_Has_No_Streams()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, EmptyResponse);
        var reader = CreateReader(handler);

        // Act
        var result = await reader.ReadAsync(Search(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ReadAsync_Should_Return_Unavailable_When_Loki_Returns_Error_Status(HttpStatusCode statusCode)
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(statusCode, "{}");
        var reader = CreateReader(handler);

        // Act
        var result = await reader.ReadAsync(Search(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Logs.Unavailable");
        result.Error.Type.Should().Be(ErrorType.Unavailable);
    }

    [Fact]
    public async Task ReadAsync_Should_Return_Unavailable_When_Response_Is_Malformed()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, "not json");
        var reader = CreateReader(handler);

        // Act
        var result = await reader.ReadAsync(Search(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Logs.Unavailable");
        result.Error.Type.Should().Be(ErrorType.Unavailable);
    }

    [Fact]
    public async Task ReadAsync_Should_Return_Unavailable_When_Request_Fails()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler(new HttpRequestException("boom"));
        var reader = CreateReader(handler);

        // Act
        var result = await reader.ReadAsync(Search(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Logs.Unavailable");
        result.Error.Type.Should().Be(ErrorType.Unavailable);
    }

    [Theory]
    [InlineData("LOKI_URL")]
    [InlineData("LOKI_USER")]
    [InlineData("LOKI_TOKEN")]
    [InlineData("LOKI_SERVICE_NAME")]
    public async Task ReadAsync_Should_Return_Not_Configured_When_Setting_Is_Missing(string missing)
    {
        // Arrange
        var settings = new Dictionary<string, string?>(ValidSettings);
        settings.Remove(missing);
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, EmptyResponse);
        var reader = CreateReader(handler, settings);

        // Act
        var result = await reader.ReadAsync(Search(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Logs.NotConfigured");
        result.Error.Type.Should().Be(ErrorType.Unavailable);
        handler.Request.Should().BeNull();
    }

    [Theory]
    [InlineData("LOKI_URL")]
    [InlineData("LOKI_USER")]
    [InlineData("LOKI_TOKEN")]
    [InlineData("LOKI_SERVICE_NAME")]
    public async Task ReadAsync_Should_Return_Not_Configured_When_Setting_Is_Empty(string empty)
    {
        // Arrange
        var settings = new Dictionary<string, string?>(ValidSettings) { [empty] = "" };
        var handler = new FakeHttpMessageHandler(HttpStatusCode.OK, EmptyResponse);
        var reader = CreateReader(handler, settings);

        // Act
        var result = await reader.ReadAsync(Search(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Logs.NotConfigured");
        result.Error.Type.Should().Be(ErrorType.Unavailable);
        handler.Request.Should().BeNull();
    }

    private static string QueryParameter(FakeHttpMessageHandler handler, string name) =>
        HttpUtility.ParseQueryString(handler.Request!.RequestUri!.Query)[name]!;

    private static string Nanoseconds(DateTimeOffset value) =>
        ((value.UtcTicks - DateTimeOffset.UnixEpoch.UtcTicks) * 100).ToString();

    private sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode statusCode;
        private readonly string body;
        private readonly Exception? exception;

        public FakeHttpMessageHandler(HttpStatusCode statusCode, string body)
        {
            this.statusCode = statusCode;
            this.body = body;
        }

        public FakeHttpMessageHandler(Exception exception)
        {
            this.exception = exception;
            body = string.Empty;
        }

        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;

            if (exception is not null)
            {
                throw exception;
            }

            return Task.FromResult(new HttpResponseMessage(statusCode) { Content = new StringContent(body) });
        }
    }
}
