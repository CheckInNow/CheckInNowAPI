import { readdirSync, readFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { type DefaultTheme } from 'vitepress'
import { withMermaid } from 'vitepress-plugin-mermaid'

const docsDir = fileURLToPath(new URL('..', import.meta.url))
const repoUrl = 'https://github.com/CheckInNow/CheckInNowAPI'

function readTitle(path: string): string {
  const heading = readFileSync(path, 'utf-8').match(/^# (.+)$/m)

  if (!heading) {
    throw new Error(`Missing "# " heading in ${path}`)
  }

  return heading[1].trim()
}

function section(
  text: string,
  dir: string,
  format: (title: string, file: string) => string = title => title
): DefaultTheme.SidebarItem {
  const items = readdirSync(`${docsDir}${dir}`)
    .filter(file => file.endsWith('.md'))
    .sort()
    .map(file => ({
      text: format(readTitle(`${docsDir}${dir}/${file}`), file),
      link: `/${dir}/${file.replace(/\.md$/, '')}`
    }))

  return { text, collapsed: true, items }
}

export default withMermaid({
  title: 'CheckInNow',
  description: 'Dokumentacja systemu do zarządzania konferencjami i check-inu uczestników',
  lang: 'pl-PL',
  base: '/CheckInNowAPI/',
  cleanUrls: true,
  vite: {
    optimizeDeps: {
      include: ['mermaid']
    },
    build: {
      chunkSizeWarningLimit: 4000
    }
  },
  themeConfig: {
    nav: [
      { text: 'Getting started', link: '/tech/uruchomienie' },
      { text: 'PRD', link: '/prd' },
      { text: 'Dokumentacja techniczna', link: '/tech/' },
      { text: 'Historyjki', link: '/stories/story-01' },
      { text: 'ADR', link: '/adr/ADR-001-architektura' }
    ],
    sidebar: [
      {
        text: 'Projekt',
        items: [
          { text: 'PRD', link: '/prd' },
          { text: 'Event storming', link: '/event-storming/event-storming' }
        ]
      },
      {
        text: 'Dokumentacja techniczna',
        collapsed: false,
        items: [
          { text: 'Przegląd systemu', link: '/tech/' },
          { text: 'Uruchomienie lokalne', link: '/tech/uruchomienie' },
          { text: 'Architektura', link: '/tech/architektura' },
          { text: 'Model danych', link: '/tech/model-danych' },
          { text: 'REST API', link: '/tech/api' },
          { text: 'Konfiguracja', link: '/tech/konfiguracja' },
          { text: 'CI/CD i wdrożenie', link: '/tech/wdrozenie' },
          { text: 'Logi i monitoring', link: '/tech/monitoring' },
          { text: 'Testy', link: '/tech/testy' }
        ]
      },
      section('Persony', 'personas'),
      section('Historyjki', 'stories', (title, file) =>
        `US-${file.match(/\d+/)![0]} ${title.replace(/^Historyjka:\s*/, '')}`),
      section('ADR', 'adr'),
      section('Retrospektywy', 'retro')
    ],
    socialLinks: [{ icon: 'github', link: repoUrl }],
    editLink: {
      pattern: `${repoUrl}/edit/main/docs/:path`,
      text: 'Edytuj na GitHubie'
    },
    search: { provider: 'local' },
    outline: { level: [2, 3], label: 'Na tej stronie' },
    docFooter: { prev: 'Poprzednia', next: 'Następna' },
    darkModeSwitchLabel: 'Motyw',
    sidebarMenuLabel: 'Menu',
    returnToTopLabel: 'Do góry'
  }
})
