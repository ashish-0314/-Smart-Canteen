import { useState } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import AuthForm from '../../components/AuthForm.jsx'
import { useAuth } from '../../context/AuthContext.jsx'
import getApiError from '../../utils/getApiError.js'

export default function RegisterPage() {
  const { register, user } = useAuth()
  const navigate = useNavigate()
  const [values, setValues] = useState({ fullName: '', email: '', phoneNumber: '', password: '' })
  const [error, setError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  if (user) return <Navigate to="/account" replace />

  const submit = async (event) => {
    event.preventDefault()
    setError('')
    setIsSubmitting(true)
    try {
      await register({ ...values, phoneNumber: values.phoneNumber || null })
      navigate('/account', { replace: true })
    } catch (requestError) {
      setError(getApiError(requestError, 'Unable to create your account.'))
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <section className="auth-page">
      <div className="auth-intro"><span className="eyebrow">Get started</span><h1>Good food, on your schedule.</h1><p>Create your account to pre-order, skip the counter queue, and receive live updates.</p></div>
      <AuthForm mode="register" values={values} onChange={(e) => setValues({ ...values, [e.target.name]: e.target.value })} onSubmit={submit} error={error} isSubmitting={isSubmitting} />
    </section>
  )
}
