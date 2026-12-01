import { useCallback, useEffect, useState } from 'react'
import { FiRefreshCw, FiSearch, FiUserPlus } from 'react-icons/fi'
import AdminSubnav from '../../components/AdminSubnav.jsx'
import { useAuth } from '../../context/AuthContext.jsx'
import adminUserApi from '../../services/adminUserApi.js'
import getApiError from '../../utils/getApiError.js'

const emptyStaff = {
  fullName: '',
  email: '',
  phoneNumber: '',
  password: '',
  role: 'KitchenStaff',
}

const roles = ['Customer', 'KitchenStaff', 'CanteenStaff', 'Admin']

const roleLabels = {
  Customer: 'Customer',
  KitchenStaff: 'Kitchen staff',
  CanteenStaff: 'Canteen staff',
  Admin: 'Admin',
}

export default function AdminUsersPage() {
  const { user: currentUser } = useAuth()
  const [users, setUsers] = useState([])
  const [roleFilter, setRoleFilter] = useState('')
  const [search, setSearch] = useState('')
  const [form, setForm] = useState(emptyStaff)
  const [isLoading, setIsLoading] = useState(true)
  const [busy, setBusy] = useState('')
  const [message, setMessage] = useState({ kind: '', text: '' })

  const load = useCallback(async () => {
    setIsLoading(true)
    try {
      const { data } = await adminUserApi.list({
        role: roleFilter || undefined,
        search: search.trim() || undefined,
      })
      setUsers(data)
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to load users.') })
    } finally {
      setIsLoading(false)
    }
  }, [roleFilter, search])

  useEffect(() => {
    load()
  }, [load])

  const submitCreate = async (event) => {
    event.preventDefault()
    setBusy('create')
    setMessage({ kind: '', text: '' })
    try {
      const { data } = await adminUserApi.create({
        ...form,
        phoneNumber: form.phoneNumber.trim() || null,
      })
      setForm(emptyStaff)
      setMessage({ kind: 'success', text: `${roleLabels[data.role] || data.role} account created for ${data.email}.` })
      await load()
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to create account.') })
    } finally {
      setBusy('')
    }
  }

  const changeRole = async (targetUser, nextRole) => {
    if (nextRole === targetUser.role) return
    setBusy(`role-${targetUser.userId}`)
    setMessage({ kind: '', text: '' })
    try {
      await adminUserApi.updateRole(targetUser.userId, nextRole)
      setMessage({ kind: 'success', text: `Updated ${targetUser.fullName} to ${roleLabels[nextRole] || nextRole}.` })
      await load()
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to change user role.') })
    } finally {
      setBusy('')
    }
  }

  const toggleActive = async (targetUser) => {
    const nextState = !targetUser.isActive
    if (!nextState && !window.confirm(`Deactivate ${targetUser.fullName} (${targetUser.email})?`)) return
    setBusy(`status-${targetUser.userId}`)
    setMessage({ kind: '', text: '' })
    try {
      await adminUserApi.updateStatus(targetUser.userId, nextState)
      setMessage({
        kind: 'success',
        text: `${targetUser.fullName} is now ${nextState ? 'active' : 'inactive'}.`,
      })
      await load()
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to update account status.') })
    } finally {
      setBusy('')
    }
  }

  return (
    <section className="admin-page">
      <AdminSubnav />

      <div className="admin-heading">
        <div>
          <span className="eyebrow">Administration</span>
          <h1>Staff &amp; users</h1>
          <p>Create Kitchen Staff and Canteen Staff logins, assign roles, and manage account access.</p>
        </div>
        <button className="button button-secondary" type="button" onClick={load} disabled={isLoading}>
          <FiRefreshCw aria-hidden="true" /> Refresh
        </button>
      </div>

      {message.text && (
        <div className={`page-message page-message-${message.kind}`} role={message.kind === 'error' ? 'alert' : 'status'}>
          {message.text}
        </div>
      )}

      <div className="admin-layout">
        <form className="admin-form" onSubmit={submitCreate}>
          <div className="form-title">
            <div>
              <span className="eyebrow">Provision staff</span>
              <h2>Create staff account</h2>
            </div>
          </div>

          <label>
            Full name
            <input
              required
              minLength="2"
              maxLength="120"
              value={form.fullName}
              onChange={(event) => setForm({ ...form, fullName: event.target.value })}
              placeholder="e.g. Ravi Kitchen"
            />
          </label>

          <label>
            Email
            <input
              required
              type="email"
              maxLength="256"
              value={form.email}
              onChange={(event) => setForm({ ...form, email: event.target.value })}
              placeholder="kitchen@smartcanteen.local"
            />
          </label>

          <div className="form-grid">
            <label>
              Role
              <select
                value={form.role}
                onChange={(event) => setForm({ ...form, role: event.target.value })}
              >
                <option value="KitchenStaff">Kitchen staff</option>
                <option value="CanteenStaff">Canteen staff</option>
                <option value="Admin">Administrator</option>
                <option value="Customer">Customer</option>
              </select>
            </label>

            <label>
              Phone <span className="optional">optional</span>
              <input
                maxLength="20"
                value={form.phoneNumber}
                onChange={(event) => setForm({ ...form, phoneNumber: event.target.value })}
                placeholder="+91..."
              />
            </label>
          </div>

          <label>
            Temporary password
            <input
              required
              type="password"
              minLength="8"
              maxLength="128"
              value={form.password}
              onChange={(event) => setForm({ ...form, password: event.target.value })}
              placeholder="Min 8 chars, upper, lower & number"
            />
          </label>

          <button className="button button-primary" type="submit" disabled={busy === 'create'}>
            <FiUserPlus aria-hidden="true" /> {busy === 'create' ? 'Creating…' : 'Create account'}
          </button>
        </form>

        <div className="admin-list-panel">
          <div className="panel-heading">
            <h2>Accounts</h2>
            <span>{users.length}</span>
          </div>

          <div className="user-filter-bar">
            <label className="search-field">
              <FiSearch aria-hidden="true" />
              <input
                type="search"
                placeholder="Search name or email"
                value={search}
                onChange={(event) => setSearch(event.target.value)}
                aria-label="Search accounts"
              />
            </label>
            <select
              value={roleFilter}
              onChange={(event) => setRoleFilter(event.target.value)}
              aria-label="Filter by role"
            >
              <option value="">All roles</option>
              {roles.map((role) => (
                <option key={role} value={role}>{roleLabels[role]}</option>
              ))}
            </select>
          </div>

          {isLoading ? (
            <p className="muted">Loading accounts…</p>
          ) : users.length === 0 ? (
            <p className="muted">No accounts match this filter.</p>
          ) : (
            <div className="item-admin-list">
              {users.map((account) => {
                const isSelf = currentUser?.userId === account.userId
                return (
                  <article className="user-admin-row" key={account.userId}>
                    <div>
                      <div className="ticket-badges">
                        <span className="role-pill">{roleLabels[account.role] || account.role}</span>
                        {isSelf && <span className="category-pill">You</span>}
                      </div>
                      <h3>{account.fullName}</h3>
                      <p>{account.email}{account.phoneNumber ? ` · ${account.phoneNumber}` : ''}</p>
                    </div>
                    <div className="user-admin-actions">
                      <select
                        aria-label={`Role for ${account.fullName}`}
                        value={account.role}
                        disabled={isSelf || busy === `role-${account.userId}`}
                        onChange={(event) => changeRole(account, event.target.value)}
                      >
                        {roles.map((role) => (
                          <option key={role} value={role}>{roleLabels[role]}</option>
                        ))}
                      </select>
                      <button
                        type="button"
                        className={`availability-toggle ${account.isActive ? 'is-on' : ''}`}
                        disabled={isSelf || busy === `status-${account.userId}`}
                        onClick={() => toggleActive(account)}
                      >
                        {account.isActive ? 'Active' : 'Inactive'}
                      </button>
                    </div>
                  </article>
                )
              })}
            </div>
          )}
        </div>
      </div>
    </section>
  )
}
