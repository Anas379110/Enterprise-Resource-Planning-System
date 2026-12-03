import { createContext, useContext, useEffect, useState, type ReactNode } from 'react'
import { messages, type Lang } from './messages'

type LangState = { lang: Lang; t: typeof messages.en; toggle: () => void }
const Ctx = createContext<LangState>(null as unknown as LangState)

export function LangProvider({ children }: { children: ReactNode }) {
  const [lang, setLang] = useState<Lang>(() => (localStorage.getItem('erp_lang') as Lang) || 'en')

  useEffect(() => {
    document.documentElement.lang = lang
    document.documentElement.dir = lang === 'ar' ? 'rtl' : 'ltr'
    localStorage.setItem('erp_lang', lang)
  }, [lang])

  const toggle = () => setLang(l => (l === 'en' ? 'ar' : 'en'))
  return <Ctx.Provider value={{ lang, t: messages[lang], toggle }}>{children}</Ctx.Provider>
}

export const useLang = () => useContext(Ctx)
