import { useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import AuthForm from '../../components/AuthForm.jsx'
import { useAuth } from '../../context/AuthContext.jsx'
import getApiError from '../../utils/getApiError.js'

function defaultRouteForRole(role) {
  if (role === 'Admin') return '/admin/orders'
  if (role === 'KitchenStaff') return '/kitchen'
  if (role === 'CanteenStaff') return '/staff'
  return '/account'
}

export default function LoginPage() {
  const { login, user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [values, setValues] = useState({ email: '', password: '' })
  const [error, setError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  if (user) return <Navigate to={defaultRouteForRole(user.role)} replace />

  const submit = async (event) => {
    event.preventDefault()
    setError('')
    setIsSubmitting(true)
    try {
      const signedInUser = await login(values)
      navigate(location.state?.from?.pathname || defaultRouteForRole(signedInUser.role), { replace: true })
    } catch (requestError) {
      setError(getApiError(requestError, 'Unable to log in.'))
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <section className="auth-page">
      <div className="auth-intro"><span className="eyebrow">Welcome back</span><h1>Pick up where you left off.</h1><p>Track active orders, queue position, and notifications from one place.</p></div>
      <AuthForm mode="login" values={values} onChange={(e) => setValues({ ...values, [e.target.name]: e.target.value })} onSubmit={submit} error={error} isSubmitting={isSubmitting} />
    </section>
  )
}
