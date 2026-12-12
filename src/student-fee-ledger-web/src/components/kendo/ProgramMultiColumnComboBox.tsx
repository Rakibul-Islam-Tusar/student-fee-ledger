import { useEffect, useRef } from 'react'
import type { Program } from '../../types/program'

type Props = {
  id: string
  programs: Program[]
  value: number | ''
  onChange: (programId: number | '') => void
}

export function ProgramMultiColumnComboBox({ id, programs, value, onChange }: Props) {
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
    const $input = $(input)
    $input.kendoMultiColumnComboBox({
      dataSource: programs.map((program) => ({
        ...program,
        searchText: `${program.programCode} ${program.programName}`,
      })),
      dataTextField: 'searchText',
      dataValueField: 'programId',
      filter: 'contains',
      suggest: true,
      valuePrimitive: true,
      clearButton: true,
      height: 360,
      columns: [
        { field: 'programCode', title: 'Program Code', width: 190 },
        { field: 'programName', title: 'Program Name', width: 300 },
        { field: 'courseCount', title: 'Courses', width: 95 },
      ],
      valueTemplate: '<span>#= programCode # — #= programName #</span>',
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
  }, [programs])

  useEffect(() => {
    const widget = widgetRef.current
    const selected = programs.find((program) => program.programId === value)
    if (widget) widget.value(value === '' ? '' : String(value))
    else if (inputRef.current) {
      inputRef.current.value = selected
        ? `${selected.programCode} — ${selected.programName}`
        : ''
    }
  }, [programs, value])

  return (
    <>
      <input
        ref={inputRef}
        id={id}
        aria-label="Program"
        list={`${id}-options`}
        onChange={(event) => {
          const raw = event.target.value
          const selected = programs.find(
            (program) =>
              String(program.programId) === raw ||
              program.programCode === raw ||
              program.programName === raw ||
              `${program.programCode} — ${program.programName}` === raw,
          )
          onChange(selected ? selected.programId : '')
        }}
      />
      <datalist id={`${id}-options`}>
        {programs.map((program) => (
          <option key={program.programId} value={String(program.programId)}>
            {program.programCode} — {program.programName}
          </option>
        ))}
      </datalist>
    </>
  )
}
