import { useEffect, useRef } from 'react'
import type { Admission } from '../../types/admission'

type Props = {
  id: string
  admissions: Admission[]
  value: number | ''
  disabled?: boolean
  onChange: (admissionId: number | '') => void
}

export function AdmissionMultiColumnComboBox({
  id,
  admissions,
  value,
  disabled = false,
  onChange,
}: Props) {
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
      dataSource: admissions.map((admission) => ({
        ...admission,
        searchText: `${admission.admissionCode} ${admission.programName} ${admission.studentName}`,
      })),
      dataTextField: 'searchText',
      dataValueField: 'admissionId',
      filter: 'contains',
      suggest: true,
      valuePrimitive: true,
      clearButton: true,
      height: 360,
      columns: [
        { field: 'admissionCode', title: 'Admission', width: 120 },
        { field: 'programName', title: 'Program', width: 240 },
        { field: 'due', title: 'Due (Tk)', width: 110 },
      ],
      valueTemplate: '<span>#= admissionCode # — #= programName #</span>',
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
  }, [admissions])

  useEffect(() => {
    const widget = widgetRef.current
    const selected = admissions.find((admission) => admission.admissionId === value)
    if (widget) {
      widget.value(value === '' ? '' : String(value))
      widget.enable(!disabled)
    } else if (inputRef.current) {
      inputRef.current.value = selected
        ? `${selected.admissionCode} — ${selected.programName}`
        : ''
    }
  }, [admissions, disabled, value])

  return (
    <>
      <input
        ref={inputRef}
        id={id}
        aria-label="Admission"
        list={`${id}-options`}
        disabled={disabled}
        onChange={(event) => {
          const raw = event.target.value
          const selected = admissions.find(
            (admission) =>
              String(admission.admissionId) === raw ||
              String(admission.admissionCode) === raw ||
              admission.programName === raw ||
              `${admission.admissionCode} — ${admission.programName}` === raw,
          )
          onChange(selected ? selected.admissionId : '')
        }}
      />
      <datalist id={`${id}-options`}>
        {admissions.map((admission) => (
          <option key={admission.admissionId} value={String(admission.admissionId)}>
            {admission.admissionCode} — {admission.programName} — Due {admission.due} Tk
          </option>
        ))}
      </datalist>
    </>
  )
}
