export const sofia = 'Europe/Sofia'
const date = new Intl.DateTimeFormat('bg-BG', { dateStyle: 'medium', timeStyle: 'short', timeZone: sofia })
const number = new Intl.NumberFormat('bg-BG', { maximumFractionDigits: 4 })
export const formatDate = (value: string) => date.format(new Date(value))
export const formatNumber = (value: number) => number.format(value)
