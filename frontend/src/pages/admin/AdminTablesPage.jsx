import { useCallback, useEffect, useState } from 'react'
import QRCode from 'qrcode'
import {
  FiCopy,
  FiDownload,
  FiEdit2,
  FiExternalLink,
  FiPlus,
  FiPrinter,
  FiRefreshCw,
  FiRotateCw,
  FiTrash2,
} from 'react-icons/fi'
import AdminSubnav from '../../components/AdminSubnav.jsx'
import tableApi from '../../services/tableApi.js'
import getApiError from '../../utils/getApiError.js'

const emptyForm = { tableNumber: '', capacity: 4, isActive: true }
const dateTime = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeStyle: 'short' })

function escapeHtml(value) {
  return String(value)
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#39;')
}

export default function AdminTablesPage() {
  const [tables, setTables] = useState([])
  const [form, setForm] = useState(emptyForm)
  const [editingId, setEditingId] = useState(null)
  const [qrPreview, setQrPreview] = useState(null)
  const [isLoading, setIsLoading] = useState(true)
  const [busy, setBusy] = useState('')
  const [message, setMessage] = useState({ kind: '', text: '' })

  const load = useCallback(async () => {
    setIsLoading(true)
    try {
      const { data } = await tableApi.adminList()
      setTables(data)
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to load tables.') })
    } finally {
      setIsLoading(false)
    }
  }, [])

  useEffect(() => {
    load()
  }, [load])

  const openQrPreview = async (tableWithQr) => {
    const fullUrl = `${window.location.origin}${tableWithQr.qrPath}`
    const dataUrl = await QRCode.toDataURL(fullUrl, {
      width: 512,
      margin: 2,
      color: { dark: '#124438', light: '#ffffff' },
    })
    setQrPreview({
      table: tableWithQr.table,
      qrPath: tableWithQr.qrPath,
      fullUrl,
      dataUrl,
    })
  }

  const submit = async (event) => {
    event.preventDefault()
    setBusy('save')
    setMessage({ kind: '', text: '' })
    const payload = {
      tableNumber: form.tableNumber.trim(),
      capacity: Number(form.capacity),
      isActive: form.isActive,
    }
    try {
      if (editingId) {
        await tableApi.adminUpdate(editingId, payload)
        setEditingId(null)
        setForm(emptyForm)
        setMessage({ kind: 'success', text: `Table ${payload.tableNumber} updated.` })
      } else {
        const { data } = await tableApi.adminCreate(payload)
        setForm(emptyForm)
        await openQrPreview(data)
        setMessage({
          kind: 'success',
          text: `Table ${data.table.tableNumber} created. Download or print its QR code now.`,
        })
      }
      await load()
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to save table.') })
    } finally {
      setBusy('')
    }
  }

  const rotateQr = async (table) => {
    if (!window.confirm(`Rotate QR code for Table ${table.tableNumber}? Any previously printed QR code for this table will immediately stop working.`)) {
      return
    }
    setBusy(`rotate-${table.tableId}`)
    setMessage({ kind: '', text: '' })
    try {
      const { data } = await tableApi.adminRotateQr(table.tableId)
      await openQrPreview(data)
      setMessage({
        kind: 'success',
        text: `Fresh QR code generated for Table ${data.table.tableNumber}. Previous QR codes are now invalidated.`,
      })
      await load()
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to rotate table QR code.') })
    } finally {
      setBusy('')
    }
  }

  const removeTable = async (table) => {
    if (!window.confirm(`Delete Table ${table.tableNumber}?`)) return
    setBusy(`delete-${table.tableId}`)
    setMessage({ kind: '', text: '' })
    try {
      await tableApi.adminDelete(table.tableId)
      if (qrPreview?.table?.tableId === table.tableId) setQrPreview(null)
      setMessage({ kind: 'success', text: `Table ${table.tableNumber} deleted.` })
      await load()
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to delete table.') })
    } finally {
      setBusy('')
    }
  }

  const editTable = (table) => {
    setEditingId(table.tableId)
    setForm({ tableNumber: table.tableNumber, capacity: table.capacity, isActive: table.isActive })
    document.getElementById('table-form')?.scrollIntoView({ behavior: 'smooth' })
  }

  const copyLink = async () => {
    if (!qrPreview) return
    try {
      await navigator.clipboard.writeText(qrPreview.fullUrl)
      setMessage({ kind: 'success', text: `Copied Table ${qrPreview.table.tableNumber} scan link.` })
    } catch {
      setMessage({ kind: 'error', text: 'Clipboard access was blocked by the browser.' })
    }
  }

  const printTableCard = () => {
    if (!qrPreview) return
    const popup = window.open('', '_blank', 'width=520,height=720')
    if (!popup) {
      setMessage({ kind: 'error', text: 'Allow pop-ups to print the table QR tent card.' })
      return
    }
    const safeNumber = escapeHtml(qrPreview.table.tableNumber)
    popup.document.write(`<!doctype html>
<html>
<head>
  <title>Smart Canteen — Table ${safeNumber}</title>
  <style>
    body { font-family: system-ui, sans-serif; margin: 0; padding: 36px; display: grid; place-items: center; color: #17312b; background: #fff; }
    .card { width: 340px; padding: 32px 28px; border: 2px solid #1c604d; border-radius: 20px; text-align: center; }
    .brand { text-transform: uppercase; letter-spacing: .14em; font-size: 12px; font-weight: 800; color: #1c604d; }
    h1 { margin: 10px 0 6px; font-size: 36px; }
    p { margin: 0 0 20px; color: #52615c; font-size: 14px; }
    img { width: 256px; height: 256px; display: block; margin: 0 auto 18px; }
    .foot { font-size: 12px; color: #52615c; border-top: 1px solid #dfe3dc; padding-top: 14px; }
  </style>
</head>
<body>
  <div class="card">
    <div class="brand">Smart Canteen</div>
    <h1>Table ${safeNumber}</h1>
    <p>Scan with your phone camera to browse the menu and order directly to your seat.</p>
    <img src="${qrPreview.dataUrl}" alt="QR code for Table ${safeNumber}" />
    <div class="foot">No login required for dine-in orders · Live status updates</div>
  </div>
  <script>window.onload = () => window.print();</script>
</body>
</html>`)
    popup.document.close()
  }

  return (
    <section className="admin-page">
      <AdminSubnav />

      <div className="admin-heading">
        <div>
          <span className="eyebrow">Dine-in setup</span>
          <h1>Tables &amp; QR codes</h1>
          <p>
            Create canteen tables and generate unpredictable opaque QR tokens. Only a salted SHA-256 hash is stored on the server.
          </p>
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

      {qrPreview && (
        <article className="qr-preview-card">
          <img
            className="qr-code-image"
            src={qrPreview.dataUrl}
            alt={`QR code for Table ${qrPreview.table.tableNumber}`}
          />
          <div className="qr-preview-body">
            <span className="eyebrow">Ready to print</span>
            <h2>Table {qrPreview.table.tableNumber}</h2>
            <p>
              Save or print this QR code now. Because raw QR tokens are never stored in the database, you will need to rotate the QR code to generate a new printable image later.
            </p>
            <code className="qr-url-box">{qrPreview.fullUrl}</code>
            <div className="qr-actions">
              <a
                className="button button-primary button-compact"
                href={qrPreview.dataUrl}
                download={`smart-canteen-table-${qrPreview.table.tableNumber}.png`}
              >
                <FiDownload aria-hidden="true" /> Download PNG
              </a>
              <button className="button button-secondary button-compact" type="button" onClick={printTableCard}>
                <FiPrinter aria-hidden="true" /> Print table card
              </button>
              <button className="button button-secondary button-compact" type="button" onClick={copyLink}>
                <FiCopy aria-hidden="true" /> Copy link
              </button>
              <a
                className="button button-secondary button-compact"
                href={qrPreview.qrPath}
                target="_blank"
                rel="noreferrer"
              >
                <FiExternalLink aria-hidden="true" /> Test scan
              </a>
            </div>
          </div>
        </article>
      )}

      <div className="admin-layout">
        <form className="admin-form" id="table-form" onSubmit={submit}>
          <div className="form-title">
            <div>
              <span className="eyebrow">Canteen seating</span>
              <h2>{editingId ? 'Edit table' : 'Add table'}</h2>
            </div>
            {editingId && (
              <button
                type="button"
                className="text-button"
                onClick={() => {
                  setEditingId(null)
                  setForm(emptyForm)
                }}
              >
                Cancel
              </button>
            )}
          </div>

          <div className="form-grid">
            <label>
              Table number / label
              <input
                required
                minLength="1"
                maxLength="30"
                placeholder="e.g. 1 or T-01"
                value={form.tableNumber}
                onChange={(event) => setForm({ ...form, tableNumber: event.target.value })}
              />
            </label>
            <label>
              Seating capacity
              <input
                required
                type="number"
                min="1"
                max="30"
                value={form.capacity}
                onChange={(event) => setForm({ ...form, capacity: event.target.value })}
              />
            </label>
          </div>

          <label className="check-field">
            <input
              type="checkbox"
              checked={form.isActive}
              onChange={(event) => setForm({ ...form, isActive: event.target.checked })}
            />
            Active (accepting QR scans &amp; dine-in orders)
          </label>

          <button className="button button-primary" type="submit" disabled={busy === 'save'}>
            <FiPlus aria-hidden="true" /> {editingId ? 'Save table' : 'Create table & generate QR'}
          </button>
        </form>

        <div className="admin-list-panel">
          <div className="panel-heading">
            <h2>Tables</h2>
            <span>{tables.length}</span>
          </div>

          {isLoading ? (
            <p className="muted">Loading tables…</p>
          ) : tables.length === 0 ? (
            <p className="muted">Create your first table to generate a scannable dine-in QR code.</p>
          ) : (
            <div className="item-admin-list">
              {tables.map((table) => (
                <article className="item-admin-row" key={table.tableId}>
                  <div>
                    <div className="ticket-badges">
                      <span className="table-pill">Table {table.tableNumber}</span>
                      <span className={`availability-toggle ${table.isActive ? 'is-on' : ''}`} style={{ cursor: 'default' }}>
                        {table.isActive ? 'Active' : 'Inactive'}
                      </span>
                      {table.activeOrderCount > 0 && (
                        <span className="status-pill status-preparing">{table.activeOrderCount} active</span>
                      )}
                    </div>
                    <p style={{ marginTop: '8px' }}>
                      Seats {table.capacity} · QR rotated {dateTime.format(new Date(table.qrRotatedAt))}
                    </p>
                  </div>
                  <div className="item-admin-actions">
                    <button
                      type="button"
                      className="button button-secondary button-compact"
                      disabled={busy === `rotate-${table.tableId}`}
                      onClick={() => rotateQr(table)}
                      title="Generate new QR code and invalidate the previous one"
                    >
                      <FiRotateCw aria-hidden="true" /> Rotate QR
                    </button>
                    <button type="button" title="Edit table" onClick={() => editTable(table)}>
                      <FiEdit2 />
                    </button>
                    <button
                      type="button"
                      title="Delete table"
                      disabled={busy === `delete-${table.tableId}`}
                      onClick={() => removeTable(table)}
                    >
                      <FiTrash2 />
                    </button>
                  </div>
                </article>
              ))}
            </div>
          )}
        </div>
      </div>
    </section>
  )
}
