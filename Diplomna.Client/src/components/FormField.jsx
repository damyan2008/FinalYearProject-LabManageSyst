/**
 * A labelled input (or textarea, with as="textarea") with its validation errors underneath.
 * `errors` is the array of messages for this field (from ApiError.fieldErrors).
 */
export default function FormField({
  label,
  name,
  type = 'text',
  as = 'input',
  value,
  onChange,
  errors,
  hint,
  ...inputProps
}) {
  const hasErrors = errors && errors.length > 0;
  const Control = as;

  return (
    <div className="form-field">
      <label htmlFor={name}>{label}</label>
      <Control
        id={name}
        name={name}
        type={as === 'input' ? type : undefined}
        value={value}
        onChange={onChange}
        aria-invalid={hasErrors || undefined}
        {...inputProps}
      />
      {hint && <span className="field-hint">{hint}</span>}
      {hasErrors &&
        errors.map((message) => (
          <span key={message} className="field-error">
            {message}
          </span>
        ))}
    </div>
  );
}
