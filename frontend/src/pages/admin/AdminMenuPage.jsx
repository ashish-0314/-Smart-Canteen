import { useEffect, useState } from 'react'
import { FiEdit2, FiPlus, FiRefreshCw, FiTrash2 } from 'react-icons/fi'
import AdminSubnav from '../../components/AdminSubnav.jsx'
import adminMenuApi from '../../services/adminMenuApi.js'
import getApiError from '../../utils/getApiError.js'

const emptyCategory = { categoryName: '', description: '', isActive: true }
const emptyItem = { categoryId: '', name: '', description: '', price: '', imageUrl: '', preparationTimeMinutes: 10, isAvailable: true, isActive: true }
const currency = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })

export default function AdminMenuPage() {
  const [categories, setCategories] = useState([])
  const [items, setItems] = useState([])
  const [categoryForm, setCategoryForm] = useState(emptyCategory)
  const [itemForm, setItemForm] = useState(emptyItem)
  const [editingCategoryId, setEditingCategoryId] = useState(null)
  const [editingItemId, setEditingItemId] = useState(null)
  const [isLoading, setIsLoading] = useState(true)
  const [busy, setBusy] = useState('')
  const [message, setMessage] = useState({ kind: '', text: '' })

  const load = async () => {
    setIsLoading(true)
    try {
      const [categoryResult, itemResult] = await Promise.all([adminMenuApi.categories(), adminMenuApi.items()])
      setCategories(categoryResult.data)
      setItems(itemResult.data)
      setItemForm((current) => ({ ...current, categoryId: current.categoryId || categoryResult.data.find((category) => category.isActive)?.categoryId || '' }))
    } catch (error) {
      setMessage({ kind: 'error', text: getApiError(error, 'Unable to load menu management.') })
    } finally {
      setIsLoading(false)
    }
  }

  useEffect(() => { load() }, [])

  const submitCategory = async (event) => {
    event.preventDefault()
    setBusy('category')
    setMessage({ kind: '', text: '' })
    try {
      if (editingCategoryId) await adminMenuApi.updateCategory(editingCategoryId, categoryForm)
      else await adminMenuApi.createCategory(categoryForm)
      setCategoryForm(emptyCategory)
      setEditingCategoryId(null)
      setMessage({ kind: 'success', text: `Category ${editingCategoryId ? 'updated' : 'created'} successfully.` })
      await load()
    } catch (error) {
      setMessage({ kind: 'error', text: getApiError(error, 'Unable to save category.') })
    } finally {
      setBusy('')
    }
  }

  const submitItem = async (event) => {
    event.preventDefault()
    setBusy('item')
    setMessage({ kind: '', text: '' })
    const payload = {
      ...itemForm,
      categoryId: Number(itemForm.categoryId),
      price: Number(itemForm.price),
      preparationTimeMinutes: Number(itemForm.preparationTimeMinutes),
      imageUrl: itemForm.imageUrl || null,
      description: itemForm.description || null,
    }
    try {
      if (editingItemId) await adminMenuApi.updateItem(editingItemId, payload)
      else await adminMenuApi.createItem(payload)
      setItemForm({ ...emptyItem, categoryId: categories.find((category) => category.isActive)?.categoryId || '' })
      setEditingItemId(null)
      setMessage({ kind: 'success', text: `Food item ${editingItemId ? 'updated' : 'created'} successfully.` })
      await load()
    } catch (error) {
      setMessage({ kind: 'error', text: getApiError(error, 'Unable to save food item.') })
    } finally {
      setBusy('')
    }
  }

  const editCategory = (category) => {
    setEditingCategoryId(category.categoryId)
    setCategoryForm({ categoryName: category.categoryName, description: category.description || '', isActive: category.isActive })
    document.getElementById('category-form')?.scrollIntoView({ behavior: 'smooth' })
  }

  const editItem = (item) => {
    setEditingItemId(item.foodItemId)
    setItemForm({ categoryId: item.categoryId, name: item.name, description: item.description || '', price: item.price, imageUrl: item.imageUrl || '', preparationTimeMinutes: item.preparationTimeMinutes, isAvailable: item.isAvailable, isActive: item.isActive })
    document.getElementById('item-form')?.scrollIntoView({ behavior: 'smooth' })
  }

  const removeCategory = async (category) => {
    if (!window.confirm(`Delete “${category.categoryName}”?`)) return
    setBusy(`category-${category.categoryId}`)
    try {
      await adminMenuApi.deleteCategory(category.categoryId)
      await load()
    } catch (error) {
      setMessage({ kind: 'error', text: getApiError(error, 'Unable to delete category.') })
    } finally { setBusy('') }
  }

  const removeItem = async (item) => {
    if (!window.confirm(`Delete “${item.name}”?`)) return
    setBusy(`item-${item.foodItemId}`)
    try {
      await adminMenuApi.deleteItem(item.foodItemId)
      await load()
    } catch (error) {
      setMessage({ kind: 'error', text: getApiError(error, 'Unable to delete food item.') })
    } finally { setBusy('') }
  }

  const toggleAvailability = async (item) => {
    setBusy(`availability-${item.foodItemId}`)
    try {
      await adminMenuApi.setAvailability(item.foodItemId, !item.isAvailable)
      await load()
    } catch (error) {
      setMessage({ kind: 'error', text: getApiError(error, 'Unable to update availability.') })
    } finally { setBusy('') }
  }

  return (
    <section className="admin-page">
      <AdminSubnav />
      <div className="admin-heading"><div><span className="eyebrow">Administration</span><h1>Menu management</h1><p>Keep customer-facing categories, prices, preparation times, and availability accurate.</p></div><button className="button button-secondary" type="button" onClick={load} disabled={isLoading}><FiRefreshCw aria-hidden="true" /> Refresh</button></div>
      {message.text && <div className={`page-message page-message-${message.kind}`} role={message.kind === 'error' ? 'alert' : 'status'}>{message.text}</div>}

      <div className="admin-layout">
        <form className="admin-form" id="category-form" onSubmit={submitCategory}>
          <div className="form-title"><div><span className="eyebrow">Categories</span><h2>{editingCategoryId ? 'Edit category' : 'Add category'}</h2></div>{editingCategoryId && <button type="button" className="text-button" onClick={() => { setEditingCategoryId(null); setCategoryForm(emptyCategory) }}>Cancel</button>}</div>
          <label>Name<input required minLength="2" maxLength="80" value={categoryForm.categoryName} onChange={(event) => setCategoryForm({ ...categoryForm, categoryName: event.target.value })} /></label>
          <label>Description<textarea maxLength="500" rows="3" value={categoryForm.description} onChange={(event) => setCategoryForm({ ...categoryForm, description: event.target.value })} /></label>
          <label className="check-field"><input type="checkbox" checked={categoryForm.isActive} onChange={(event) => setCategoryForm({ ...categoryForm, isActive: event.target.checked })} /> Active and visible</label>
          <button className="button button-primary" type="submit" disabled={busy === 'category'}><FiPlus aria-hidden="true" /> {editingCategoryId ? 'Save category' : 'Create category'}</button>
        </form>

        <div className="admin-list-panel">
          <div className="panel-heading"><h2>Categories</h2><span>{categories.length}</span></div>
          {isLoading ? <p className="muted">Loading…</p> : categories.length === 0 ? <p className="muted">Create the first category to add food items.</p> : <div className="compact-list">{categories.map((category) => <div className="compact-row" key={category.categoryId}><div><strong>{category.categoryName}</strong><span>{category.foodItemCount} items · {category.isActive ? 'Active' : 'Hidden'}</span></div><div className="row-actions"><button type="button" title="Edit category" onClick={() => editCategory(category)}><FiEdit2 /></button><button type="button" title="Delete category" disabled={busy === `category-${category.categoryId}`} onClick={() => removeCategory(category)}><FiTrash2 /></button></div></div>)}</div>}
        </div>
      </div>

      <div className="admin-layout admin-layout-items">
        <form className="admin-form" id="item-form" onSubmit={submitItem}>
          <div className="form-title"><div><span className="eyebrow">Food items</span><h2>{editingItemId ? 'Edit item' : 'Add item'}</h2></div>{editingItemId && <button type="button" className="text-button" onClick={() => { setEditingItemId(null); setItemForm({ ...emptyItem, categoryId: categories.find((category) => category.isActive)?.categoryId || '' }) }}>Cancel</button>}</div>
          <div className="form-grid"><label>Name<input required minLength="2" maxLength="120" value={itemForm.name} onChange={(event) => setItemForm({ ...itemForm, name: event.target.value })} /></label><label>Category<select required value={itemForm.categoryId} onChange={(event) => setItemForm({ ...itemForm, categoryId: event.target.value })}><option value="">Select category</option>{categories.filter((category) => category.isActive).map((category) => <option key={category.categoryId} value={category.categoryId}>{category.categoryName}</option>)}</select></label><label>Price (₹)<input required type="number" min="0.01" max="100000" step="0.01" value={itemForm.price} onChange={(event) => setItemForm({ ...itemForm, price: event.target.value })} /></label><label>Preparation (minutes)<input required type="number" min="1" max="480" value={itemForm.preparationTimeMinutes} onChange={(event) => setItemForm({ ...itemForm, preparationTimeMinutes: event.target.value })} /></label></div>
          <label>Description<textarea maxLength="1000" rows="3" value={itemForm.description} onChange={(event) => setItemForm({ ...itemForm, description: event.target.value })} /></label>
          <label>Image URL <span className="optional">optional</span><input type="url" maxLength="1000" placeholder="https://…" value={itemForm.imageUrl} onChange={(event) => setItemForm({ ...itemForm, imageUrl: event.target.value })} /></label>
          <div className="check-row"><label className="check-field"><input type="checkbox" checked={itemForm.isAvailable} onChange={(event) => setItemForm({ ...itemForm, isAvailable: event.target.checked })} /> Available now</label><label className="check-field"><input type="checkbox" checked={itemForm.isActive} onChange={(event) => setItemForm({ ...itemForm, isActive: event.target.checked })} /> Active</label></div>
          <button className="button button-primary" type="submit" disabled={busy === 'item' || categories.every((category) => !category.isActive)}><FiPlus aria-hidden="true" /> {editingItemId ? 'Save item' : 'Create item'}</button>
        </form>

        <div className="admin-list-panel">
          <div className="panel-heading"><h2>Food items</h2><span>{items.length}</span></div>
          {isLoading ? <p className="muted">Loading…</p> : items.length === 0 ? <p className="muted">No food items have been added.</p> : <div className="item-admin-list">{items.map((item) => <article className="item-admin-row" key={item.foodItemId}><div><span className="category-pill">{item.categoryName}</span><h3>{item.name}</h3><p>{currency.format(item.price)} · {item.preparationTimeMinutes} min</p></div><div className="item-admin-actions"><button type="button" className={`availability-toggle ${item.isAvailable ? 'is-on' : ''}`} disabled={busy === `availability-${item.foodItemId}`} onClick={() => toggleAvailability(item)}>{item.isAvailable ? 'Available' : 'Unavailable'}</button><button type="button" title="Edit item" onClick={() => editItem(item)}><FiEdit2 /></button><button type="button" title="Delete item" disabled={busy === `item-${item.foodItemId}`} onClick={() => removeItem(item)}><FiTrash2 /></button></div></article>)}</div>}
        </div>
      </div>
    </section>
  )
}
