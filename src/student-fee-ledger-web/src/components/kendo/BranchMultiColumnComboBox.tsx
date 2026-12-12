import { useEffect, useRef } from 'react'
import type { Branch } from '../../types/branch'

type BranchMultiColumnComboBoxProps = {
  id: string
  branches: Branch[]
  value: number | ''
  disabled?: boolean
  onChange: (branchId: number | '') => void
}

type BranchLookup = Branch & {
  searchText: string
}

/**
 * Adapter for the Kendo UI for jQuery MultiColumnComboBox already bundled by
 * the application. This is intentionally scoped to the Program form.
 */
export function BranchMultiColumnComboBox({
  id,
  branches,
  value,
  disabled = false,
  onChange,
}: BranchMultiColumnComboBoxProps) {
  const inputRef = useRef<HTMLInputElement>(null)
  const widgetRef = useRef<any>(null)
  const onChangeRef = useRef(onChange)

  useEffect(() => {
    onChangeRef.current = onChange
  }, [onChange])

  useEffect(() => {
    const $ = window.jQuery
    const input = inputRef.current
    if (!input || !$?.fn?.kendoMultiColumnComboBox) return

    const data: BranchLookup[] = branches.map((branch) => ({
      ...branch,
      searchText: `${branch.branchCode} ${branch.branchName}`,
    }))

    const $input = $(input)
    $input.kendoMultiColumnComboBox({
      dataSource: data,
      dataTextField: 'searchText',
      dataValueField: 'branchId',
      filter: 'contains',
      suggest: true,
      valuePrimitive: true,
      placeholder: 'All Branches',
      autoBind: true,
      clearButton: true,
      height: 360,
      columns: [
        { field: 'branchCode', title: 'Branch Code', width: 130 },
        { field: 'branchName', title: 'Branch Name', width: 300 },
        { field: 'isActive', title: 'Status', width: 110 },
      ],
      template:
        '<span class="program-branch-option-code">#= branchCode #</span>' +
        '<span class="program-branch-option-name">#= branchName #</span>' +
        '# if (!isActive) { #<span class="program-branch-option-status">Inactive</span># } #',
      valueTemplate:
        '<span>#= branchCode # — #= branchName #</span>',
      change: (event: any) => {
        const selected = event.sender.value()
        onChangeRef.current(selected === '' ? '' : Number(selected))
      },
    })

    widgetRef.current = $input.data('kendoMultiColumnComboBox')
    return () => {
      widgetRef.current?.destroy()
      widgetRef.current = null
    }
  }, [branches])

  useEffect(() => {
    const widget = widgetRef.current
    if (widget) {
      const selected = branches.find((branch) => branch.branchId === value)
      // Kendo's value() can display the primitive value (the branch id) while
      // its data source is still settling. Set the visible text explicitly so
      // the topbar always shows the branch name.
      widget.value(value === '' ? '' : value)
      widget.text(selected ? `${selected.branchCode} — ${selected.branchName}` : 'All Branches')
      widget.enable(!disabled)
    } else if (inputRef.current) {
      const selected = branches.find((branch) => branch.branchId === value)
      inputRef.current.value = selected
        ? `${selected.branchCode} — ${selected.branchName}`
        : ''
    }
  }, [branches, value, disabled])

  return (
    <>
      <input
        ref={inputRef}
        id={id}
        aria-label="Branch"
        list={`${id}-options`}
        disabled={disabled}
        onChange={(event) => {
          const rawValue = event.target.value
          const selected = branches.find(
            (branch) =>
              String(branch.branchId) === rawValue ||
              `${branch.branchCode} — ${branch.branchName}` === rawValue ||
              branch.branchName === rawValue,
          )
          onChange(selected ? selected.branchId : '')
        }}
      />
      <datalist id={`${id}-options`}>
        {branches.map((branch) => (
          <option key={branch.branchId} value={String(branch.branchId)}>
            {branch.branchCode} — {branch.branchName}
          </option>
        ))}
      </datalist>
    </>
  )
}
