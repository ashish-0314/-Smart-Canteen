import { useCallback, useEffect, useState } from 'react'
import { FiStar, FiTrash2, FiX } from 'react-icons/fi'
import { useAuth } from '../context/AuthContext.jsx'
import reviewApi from '../services/reviewApi.js'
import getApiError from '../utils/getApiError.js'

const dateTime = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium' })

export default function FoodReviewsModal({ item, onClose, onChanged }) {
  const { user } = useAuth()
  const [detail, setDetail] = useState(null)
  const [rating, setRating] = useState(5)
  const [comment, setComment] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')

  const load = useCallback(() => {
    setIsLoading(true)
    setError('')
    reviewApi.byFoodItem(item.foodItemId)
      .then(({ data }) => {
        setDetail(data)
        const mine = user ? data.reviews.find((r) => r.userId === user.userId) : null
        if (mine) {
          setRating(mine.rating)
          setComment(mine.comment || '')
        }
      })
      .catch((requestError) => setError(getApiError(requestError, 'Unable to load reviews.')))
      .finally(() => setIsLoading(false))
  }, [item.foodItemId, user])

  useEffect(() => {
    load()
  }, [load])

  const submit = async (event) => {
    event.preventDefault()
    setBusy(true)
    setError('')
    setSuccess('')
    try {
      await reviewApi.upsert({
        foodItemId: item.foodItemId,
        rating,
        comment: comment.trim() || null,
      })
      setSuccess('Your review has been saved.')
      load()
      onChanged?.()
    } catch (requestError) {
      setError(getApiError(requestError, 'Unable to save review.'))
    } finally {
      setBusy(false)
    }
  }

  const remove = async (reviewId) => {
    if (!window.confirm('Delete this review?')) return
    setBusy(true)
    setError('')
    try {
      await reviewApi.remove(reviewId)
      setComment('')
      setRating(5)
      setSuccess('Review removed.')
      load()
      onChanged?.()
    } catch (requestError) {
      setError(getApiError(requestError, 'Unable to delete review.'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="modal-backdrop" role="dialog" aria-modal="true" aria-label={`Reviews for ${item.name}`}>
      <div className="modal-card">
        <header className="modal-header">
          <div>
            <span className="eyebrow">Ratings &amp; reviews</span>
            <h2>{item.name}</h2>
            {detail && (
              <p className="muted" style={{ margin: '4px 0 0' }}>
                {detail.reviewCount > 0
                  ? `${detail.averageRating.toFixed(1)} ★ across ${detail.reviewCount} ${detail.reviewCount === 1 ? 'review' : 'reviews'}`
                  : 'No reviews yet — be the first to rate this item.'}
              </p>
            )}
          </div>
          <button className="modal-close" type="button" onClick={onClose} aria-label="Close reviews">
            <FiX />
          </button>
        </header>

        {error && <div className="page-message page-message-error" role="alert">{error}</div>}
        {success && <div className="page-message page-message-success" role="status">{success}</div>}

        {user?.role === 'Customer' && (
          <form className="review-form" onSubmit={submit}>
            <div className="star-picker" role="radiogroup" aria-label="Star rating">
              {[1, 2, 3, 4, 5].map((value) => (
                <button
                  key={value}
                  type="button"
                  className={`star-btn ${value <= rating ? 'is-filled' : ''}`}
                  onClick={() => setRating(value)}
                  aria-label={`${value} star${value === 1 ? '' : 's'}`}
                >
                  <FiStar />
                </button>
              ))}
              <span>{rating} / 5</span>
            </div>
            <textarea
              rows="2"
              maxLength="1000"
              placeholder="Share how it tasted (optional)…"
              value={comment}
              onChange={(event) => setComment(event.target.value)}
            />
            <button className="button button-primary button-compact" type="submit" disabled={busy}>
              {busy ? 'Saving…' : 'Save review'}
            </button>
          </form>
        )}

        <div className="reviews-list">
          {isLoading ? (
            <p className="muted">Loading reviews…</p>
          ) : !detail || detail.reviews.length === 0 ? (
            <p className="muted">No written reviews yet.</p>
          ) : (
            detail.reviews.map((review) => {
              const canDelete = user && (user.userId === review.userId || user.role === 'Admin')
              return (
                <article className="review-item" key={review.reviewId}>
                  <div className="review-item-head">
                    <div>
                      <strong>{review.reviewerName}</strong>
                      <span className="review-stars">{'★'.repeat(review.rating)}{'☆'.repeat(5 - review.rating)}</span>
                    </div>
                    <div className="review-item-meta">
                      <span>{dateTime.format(new Date(review.updatedAt))}</span>
                      {canDelete && (
                        <button type="button" className="remove-button" onClick={() => remove(review.reviewId)} title="Delete review">
                          <FiTrash2 />
                        </button>
                      )}
                    </div>
                  </div>
                  {review.comment && <p>{review.comment}</p>}
                </article>
              )
            })
          )}
        </div>
      </div>
    </div>
  )
}
