import { useCallback, useEffect, useMemo, useState } from 'react'
import { FiClock, FiSearch, FiSliders, FiStar } from 'react-icons/fi'
import FoodImage from '../components/FoodImage.jsx'
import FoodReviewsModal from '../components/FoodReviewsModal.jsx'
import TableSessionBanner from '../components/TableSessionBanner.jsx'
import menuApi from '../services/menuApi.js'
import reviewApi from '../services/reviewApi.js'
import getApiError from '../utils/getApiError.js'
import { useCart } from '../context/CartContext.jsx'

const currency = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })

export default function MenuPage() {
  const { addItem } = useCart()
  const [categories, setCategories] = useState([])
  const [items, setItems] = useState([])
  const [reviewMap, setReviewMap] = useState({})
  const [reviewItem, setReviewItem] = useState(null)
  const [filters, setFilters] = useState({ search: '', categoryId: '', sort: 'name' })
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')
  const [addedItemId, setAddedItemId] = useState(null)

  const loadReviewSummaries = useCallback(() => {
    reviewApi.summaries()
      .then(({ data }) => {
        const next = {}
        data.forEach((entry) => { next[entry.foodItemId] = entry })
        setReviewMap(next)
      })
      .catch(() => {})
  }, [])

  const addToCart = (item) => {
    addItem(item)
    setAddedItemId(item.foodItemId)
    window.setTimeout(() => setAddedItemId((current) => current === item.foodItemId ? null : current), 1200)
  }

  useEffect(() => {
    menuApi.categories()
      .then(({ data }) => setCategories(data))
      .catch((requestError) => setError(getApiError(requestError, 'Unable to load categories.')))
    loadReviewSummaries()
  }, [loadReviewSummaries])

  useEffect(() => {
    let active = true
    const timer = window.setTimeout(() => {
      setIsLoading(true)
      setError('')
      menuApi.items(filters)
        .then(({ data }) => active && setItems(data))
        .catch((requestError) => active && setError(getApiError(requestError, 'Unable to load the menu.')))
        .finally(() => active && setIsLoading(false))
    }, filters.search ? 250 : 0)
    return () => {
      active = false
      window.clearTimeout(timer)
    }
  }, [filters])

  const activeCategory = useMemo(
    () => categories.find((category) => category.categoryId === Number(filters.categoryId)),
    [categories, filters.categoryId],
  )

  return (
    <section className="menu-page">
      <TableSessionBanner />
      <div className="menu-heading">
        <div><span className="eyebrow">Fresh from the kitchen</span><h1>Today&apos;s menu</h1><p>Search what is available now and see the preparation time before ordering.</p></div>
        <div className="menu-count"><strong>{items.length}</strong><span>{items.length === 1 ? 'item' : 'items'} available</span></div>
      </div>

      <div className="menu-toolbar" aria-label="Menu filters">
        <label className="search-field"><FiSearch aria-hidden="true" /><input type="search" value={filters.search} placeholder="Search food or drinks" onChange={(event) => setFilters({ ...filters, search: event.target.value })} /></label>
        <label><span className="sr-only">Category</span><select value={filters.categoryId} onChange={(event) => setFilters({ ...filters, categoryId: event.target.value })}><option value="">All categories</option>{categories.map((category) => <option key={category.categoryId} value={category.categoryId}>{category.categoryName}</option>)}</select></label>
        <label className="sort-field"><FiSliders aria-hidden="true" /><span className="sr-only">Sort menu</span><select value={filters.sort} onChange={(event) => setFilters({ ...filters, sort: event.target.value })}><option value="name">Name</option><option value="price-asc">Price: low to high</option><option value="price-desc">Price: high to low</option><option value="prep">Fastest first</option></select></label>
      </div>

      {activeCategory?.description && <p className="category-note"><strong>{activeCategory.categoryName}:</strong> {activeCategory.description}</p>}
      {error && <div className="page-message page-message-error" role="alert">{error}</div>}
      {isLoading ? <div className="menu-loading" role="status">Loading the menu…</div> : items.length === 0 ? (
        <div className="menu-empty"><FiSearch aria-hidden="true" /><h2>No matching items</h2><p>Try a different search or category.</p></div>
      ) : (
        <div className="food-grid">
          {items.map((item) => (
            <article className="food-card" key={item.foodItemId}>
              <FoodImage src={item.imageUrl} name={item.name} />
              <div className="food-card-body">
                <div className="food-card-top"><span className="category-pill">{item.categoryName}</span><span className="prep-time"><FiClock aria-hidden="true" /> {item.preparationTimeMinutes} min</span></div>
                <h2>{item.name}</h2>
                <button
                  type="button"
                  className="rating-trigger"
                  onClick={() => setReviewItem(item)}
                >
                  <FiStar aria-hidden="true" />
                  {reviewMap[item.foodItemId]
                    ? `${reviewMap[item.foodItemId].averageRating.toFixed(1)} (${reviewMap[item.foodItemId].reviewCount})`
                    : 'Rate & review'}
                </button>
                <p>{item.description || 'Freshly prepared by the canteen kitchen.'}</p>
                <div className="food-card-footer"><strong>{currency.format(item.price)}</strong><button type="button" className="button button-primary" onClick={() => addToCart(item)}>{addedItemId === item.foodItemId ? 'Added' : 'Add to cart'}</button></div>
              </div>
            </article>
          ))}
        </div>
      )}
      {reviewItem && (
        <FoodReviewsModal
          item={reviewItem}
          onClose={() => setReviewItem(null)}
          onChanged={loadReviewSummaries}
        />
      )}
    </section>
  )
}
