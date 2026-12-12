import { useEffect, useRef } from 'react'

export type KendoGridColumn = Record<string, unknown>

type KendoGridProps<T = any> = {
  columns: KendoGridColumn[]
  data: T[]
  rowKey?: string
  pageSize?: number
  pageSizes?: number[]
  height?: number | string
  searchFields?: string[]
  searchPlaceholder?: string
  exportFileName?: string
  enableExport?: boolean
  onRefresh?: () => void
  onAction?: (action: string, item: T) => void
}

/**
 * Thin React adapter around Kendo UI for jQuery Grid.
 *
 * React owns only the wrapper <div>. Kendo owns everything inside it:
 * initialize once after mount, feed data through the dataSource, and
 * destroy on cleanup so React StrictMode's double mount stays safe.
 */
export function KendoGrid<T = any>({
  columns,
  data,
  rowKey = 'id',
  pageSize = 20,
  pageSizes = [10, 20, 50, 100],
  height,
  searchFields = [],
  searchPlaceholder = 'Search...',
  exportFileName = 'grid-export',
  enableExport = true,
  onRefresh,
  onAction,
}: KendoGridProps<T>) {
  const hostRef = useRef<HTMLDivElement>(null)
  const gridRef = useRef<any>(null)
  const searchRef = useRef('')

  const onActionRef = useRef(onAction)
  const onRefreshRef = useRef(onRefresh)
  const searchFieldsRef = useRef(searchFields)
  const applySearchRef = useRef<(value: string) => void>(() => {})

  // Keep the latest callbacks/options available to Kendo's long-lived handlers.
  useEffect(() => {
    onActionRef.current = onAction
  }, [onAction])

  useEffect(() => {
    onRefreshRef.current = onRefresh
  }, [onRefresh])

  useEffect(() => {
    searchFieldsRef.current = searchFields
  }, [searchFields])

  useEffect(() => {
    const $ = window.jQuery
    const host = hostRef.current
    if (!host || !$) return

    const $host = $(host)

    const applySearch = (value: string) => {
      const grid = gridRef.current
      if (!grid) return

      const dataSource = grid.dataSource
      const fields = searchFieldsRef.current

      if (!value || fields.length === 0) {
        dataSource.filter(null)
      } else {
        dataSource.filter({
          logic: 'or',
          filters: fields.map((field) => ({
            field,
            operator: 'contains',
            value,
          })),
        })
      }

      dataSource.page(1)
    }
    applySearchRef.current = applySearch

    const toolbar: any[] = [
      {
        template:
          `<input type="search" class="k-textbox kendo-grid-search" ` +
          `placeholder="${searchPlaceholder}" aria-label="Search grid" />`,
      },
      {
        template:
          '<button type="button" class="k-button kendo-grid-refresh">Refresh</button>',
      },
    ]

    if (enableExport) {
      toolbar.push({ name: 'excel', text: 'Export Excel' })
    }

    $host.kendoGrid({
      dataSource: {
        data: [],
        pageSize,
        schema: { model: { id: rowKey } },
      },
      columns,
      height,
      sortable: { mode: 'multiple', allowUnsort: true, showIndexes: true },
      filterable: {
        mode: 'menu',
        operators: {
          string: {
            contains: 'Contains',
            startswith: 'Starts with',
            eq: 'Equals',
          },
          boolean: { eq: 'Equals' },
        },
      },
      groupable: true,
      resizable: true,
      reorderable: true,
      columnMenu: true,
      navigatable: true,
      selectable: 'row',
      pageable: {
        refresh: true,
        pageSizes,
        buttonCount: 5,
        numeric: false,
        input: false,
      },
      toolbar,
      excel: enableExport
        ? { fileName: `${exportFileName}.xlsx`, allPages: true, filterable: true }
        : undefined,
      noRecords: { template: 'No records found.' },
    })

    gridRef.current = $host.data('kendoGrid')

    $host.on('input.kendoAdapter', '.kendo-grid-search', (event: any) => {
      const value = (event.currentTarget as HTMLInputElement).value.trim()
      searchRef.current = value
      applySearch(value)
    })

    $host.on('click.kendoAdapter', '.kendo-grid-refresh', (event: any) => {
      event.preventDefault()
      onRefreshRef.current?.()
    })

    $host.on('click.kendoAdapter', '[data-action]', (event: any) => {
      event.preventDefault()
      const element = event.currentTarget as HTMLElement
      const action = element.dataset.action ?? ''
      const key = element.dataset.key
      const items: any[] = gridRef.current?.dataSource?.data() ?? []
      const item = items.find((candidate) => String(candidate[rowKey]) === key)
      if (item) onActionRef.current?.(action, item)
    })

    return () => {
      gridRef.current?.destroy()
      gridRef.current = null
      applySearchRef.current = () => {}
      searchRef.current = ''
      $host.off('.kendoAdapter')
      $host.empty()
      $host.removeClass('k-grid k-widget k-grid-display-block k-auto-scrollable')
    }
    // Initialize once; later data changes flow through the dataSource effect.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  useEffect(() => {
    const grid = gridRef.current
    if (!grid) return

    grid.dataSource.data(data ?? [])
    applySearchRef.current(searchRef.current)
  }, [data])

  return <div ref={hostRef} />
}
