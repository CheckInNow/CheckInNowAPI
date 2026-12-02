namespace Infrastructure.Logs;

// Shape of GET /loki/api/v1/query_range for log (stream) queries:
//{
//  "data": {                                   // LokiQueryRangeResponse.Data
//    "result": [                               // LokiQueryRangeData.Result
//      {
//        "stream": { "detected_level": "error", "trace_id": "abc" },   // LokiStream.Stream
//        "values": [ ["1764686102701245200", "Failed"] ]              // LokiStream.Values [unix ns, line]
//      }
//    ]
//  }
//}

public sealed record LokiQueryRangeResponse(LokiQueryRangeData? Data);

public sealed record LokiQueryRangeData(IReadOnlyList<LokiStream>? Result);

public sealed record LokiStream(IReadOnlyDictionary<string, string>? Stream, IReadOnlyList<string?[]>? Values);
