export interface Column {
  key: string
  label: string
  sortable?: boolean
  align?: 'start' | 'end'
}

export interface Sort {
  key: string
  direction: 'asc' | 'desc'
}
