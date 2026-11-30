import { forwardRef, type InputHTMLAttributes } from "react";

interface Props extends InputHTMLAttributes<HTMLInputElement> {
  label?: string;
  error?: string | null;
}

export const TextInput = forwardRef<HTMLInputElement, Props>(function TextInput({ label, error, id, className = "", ...props }, ref) {
  const inputId = id ?? props.name;
  return (
    <div className={`field ${className}`.trim()}>
      {label && <label htmlFor={inputId}>{label}</label>}
      <input ref={ref} id={inputId} aria-invalid={Boolean(error)} {...props} />
      {error && <p className="field-error">{error}</p>}
    </div>
  );
});
