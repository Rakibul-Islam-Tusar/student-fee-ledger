import { useEffect, useRef } from 'react'
import type { Student } from '../../types/student'

type Props = {
  id: string
  students: Student[]
  value: number | ''
  disabled?: boolean
  onChange: (studentId: number | '') => void
}

export function StudentMultiColumnComboBox({
  id,
  students,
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
      dataSource: students.map((student) => ({
        ...student,
        searchText: `${student.studentCode} ${student.studentName} ${student.mobile}`,
      })),
      dataTextField: 'searchText',
      dataValueField: 'studentId',
      filter: 'contains',
      suggest: true,
      valuePrimitive: true,
      clearButton: true,
      height: 360,
      columns: [
        { field: 'studentCode', title: 'Student Code', width: 170 },
        { field: 'studentName', title: 'Student Name', width: 220 },
        { field: 'mobile', title: 'Mobile', width: 150 },
      ],
      valueTemplate: '<span>#= studentCode # — #= studentName #</span>',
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
  }, [students])

  useEffect(() => {
    const widget = widgetRef.current
    const selected = students.find((student) => student.studentId === value)
    if (widget) {
      widget.value(value === '' ? '' : String(value))
      widget.enable(!disabled)
    } else if (inputRef.current) {
      inputRef.current.value = selected
        ? `${selected.studentCode} — ${selected.studentName}`
        : ''
    }
  }, [disabled, students, value])

  return (
    <>
      <input
        ref={inputRef}
        id={id}
        aria-label="Student"
        list={`${id}-options`}
        disabled={disabled}
        onChange={(event) => {
          const raw = event.target.value
          const selected = students.find(
            (student) =>
              String(student.studentId) === raw ||
              student.studentCode === raw ||
              student.studentName === raw ||
              `${student.studentCode} — ${student.studentName}` === raw,
          )
          onChange(selected ? selected.studentId : '')
        }}
      />
      <datalist id={`${id}-options`}>
        {students.map((student) => (
          <option key={student.studentId} value={String(student.studentId)}>
            {student.studentCode} — {student.studentName} — {student.mobile}
          </option>
        ))}
      </datalist>
    </>
  )
}
