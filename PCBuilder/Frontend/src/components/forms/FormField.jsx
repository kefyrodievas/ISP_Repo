
function FormField({
  id,
  label,
  type = 'text',
  placeholder,
  required = true,
  autoComplete,
  minLength,
  defaultValue,
}) {
  return (
    <>
      <label htmlFor={id}>{label}</label>
      <input
        id={id}
        name={id}
        type={type}
        placeholder={placeholder}
        required={required}
        autoComplete={autoComplete}
        minLength={minLength}
        defaultValue={defaultValue}
      />
    </>
  )
}

export default FormField
