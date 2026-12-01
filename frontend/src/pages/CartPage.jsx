import { FiMinus, FiPlus, FiShoppingCart, FiTrash2 } from 'react-icons/fi'
import { Link } from 'react-router-dom'
import FoodImage from '../components/FoodImage.jsx'
import TableSessionBanner from '../components/TableSessionBanner.jsx'
import { useCart } from '../context/CartContext.jsx'

const currency = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })

export default function CartPage() {
  const { items, itemCount, total, setQuantity, setCustomization, removeItem } = useCart()

  if (items.length === 0) {
    return (
      <section className="empty-page cart-empty">
        <FiShoppingCart aria-hidden="true" />
        <span className="eyebrow">Your cart</span>
        <h1>Your cart is empty.</h1>
        <p>Add something from today&apos;s menu to begin an order.</p>
        <Link className="button button-primary" to="/menu">Browse the menu</Link>
      </section>
    )
  }

  return (
    <section className="order-page">
      <TableSessionBanner />
      <div className="section-heading"><span className="eyebrow">Your cart</span><h1>Review your order.</h1><p>{itemCount} {itemCount === 1 ? 'item' : 'items'} ready for checkout.</p></div>
      <div className="cart-layout">
        <div className="cart-list">
          {items.map((item) => (
            <article className="cart-item" key={item.foodItemId}>
              <FoodImage src={item.imageUrl} name={item.name} />
              <div className="cart-item-main">
                <span className="category-pill">{item.categoryName}</span>
                <h2>{item.name}</h2>
                <strong>{currency.format(item.price)}</strong>
                <label>Special instructions <span className="optional">optional</span><input maxLength="500" value={item.customization} placeholder="Less spicy, no onion…" onChange={(event) => setCustomization(item.foodItemId, event.target.value)} /></label>
              </div>
              <div className="cart-item-actions">
                <div className="quantity-control" aria-label={`Quantity for ${item.name}`}>
                  <button type="button" aria-label="Decrease quantity" onClick={() => setQuantity(item.foodItemId, item.quantity - 1)}><FiMinus /></button>
                  <span>{item.quantity}</span>
                  <button type="button" aria-label="Increase quantity" onClick={() => setQuantity(item.foodItemId, item.quantity + 1)}><FiPlus /></button>
                </div>
                <strong>{currency.format(item.price * item.quantity)}</strong>
                <button className="remove-button" type="button" onClick={() => removeItem(item.foodItemId)}><FiTrash2 /> Remove</button>
              </div>
            </article>
          ))}
        </div>
        <aside className="order-summary">
          <span className="eyebrow">Summary</span>
          <dl><div><dt>Items</dt><dd>{itemCount}</dd></div><div className="summary-total"><dt>Total</dt><dd>{currency.format(total)}</dd></div></dl>
          <p>Final prices and availability are verified securely when you place the order.</p>
          <Link className="button button-primary" to="/checkout">Continue to checkout</Link>
          <Link className="text-link" to="/menu">Add more items</Link>
        </aside>
      </div>
    </section>
  )
}
