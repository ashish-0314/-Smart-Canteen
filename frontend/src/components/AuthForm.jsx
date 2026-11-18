import { Link } from 'react-router-dom'

export default function AuthForm({ mode, values, onChange, onSubmit, error, isSubmitting }) {
  const isRegister = mode === 'register'
  return (
    <form className="auth-form" onSubmit={onSubmit}>
      {isRegister && (
        <label>
          Full name
          <input name="fullName" value={values.fullName} onChange={onChange} autoComplete="name" minLength="2" maxLength="120" required />
        </label>
      )}
      <label>
        Email address
        <input name="email" value={values.email} onChange={onChange} type="email" autoComplete="email" maxLength="256" required />
      </label>
      {isRegister && (
        <label>
          Phone number <span className="optional">Optional</span>
          <input name="phoneNumber" value={values.phoneNumber} onChange={onChange} type="tel" autoComplete="tel" maxLength="20" />
        </label>
      )}
      <label>
        Password
        <input name="password" value={values.password} onChange={onChange} type="password" autoComplete={isRegister ? 'new-password' : 'current-password'} minLength="8" maxLength="128" required />
        {isRegister && <small>At least 8 characters with uppercase, lowercase, and a number.</small>}
      </label>
      {error && <div className="form-error" role="alert">{error}</div>}
      <button className="button button-primary auth-submit" disabled={isSubmitting} type="submit">
        {isSubmitting ? 'Please wait…' : isRegister ? 'Create account' : 'Log in'}
      </button>
      <p className="form-switch">
        {isRegister ? 'Already registered?' : 'New to Smart Canteen?'}{' '}
        <Link to={isRegister ? '/login' : '/register'}>{isRegister ? 'Log in' : 'Create an account'}</Link>
      </p>
    </form>
  )
}
