import { createContext, useContext, useEffect, useMemo, useState } from 'react'

const CartContext = createContext(null)
const storageKey = 'smart-canteen-cart'

function readCart() {
  try {
    const value = JSON.parse(localStorage.getItem(storageKey))
    return Array.isArray(value) ? value.filter((item) => item?.foodItemId && item?.quantity > 0) : []
  } catch {
    return []
  }
}

export function CartProvider({ children }) {
  const [items, setItems] = useState(readCart)

  useEffect(() => {
    localStorage.setItem(storageKey, JSON.stringify(items))
  }, [items])

  const addItem = (item) => {
    setItems((current) => {
      const existing = current.find((candidate) => candidate.foodItemId === item.foodItemId)
      if (existing) {
        return current.map((candidate) => candidate.foodItemId === item.foodItemId
          ? { ...candidate, quantity: Math.min(20, candidate.quantity + 1) }
          : candidate)
      }
      return [...current, {
        foodItemId: item.foodItemId,
        name: item.name,
        categoryName: item.categoryName,
        price: Number(item.price),
        imageUrl: item.imageUrl || null,
        preparationTimeMinutes: item.preparationTimeMinutes,
        quantity: 1,
        customization: '',
      }]
    })
  }

  const setQuantity = (foodItemId, quantity) => {
    const nextQuantity = Math.max(1, Math.min(20, Number(quantity) || 1))
    setItems((current) => current.map((item) => item.foodItemId === foodItemId
      ? { ...item, quantity: nextQuantity }
      : item))
  }

  const setCustomization = (foodItemId, customization) => {
    setItems((current) => current.map((item) => item.foodItemId === foodItemId
      ? { ...item, customization }
      : item))
  }

  const removeItem = (foodItemId) => setItems((current) => current.filter((item) => item.foodItemId !== foodItemId))
  const clearCart = () => setItems([])
  const itemCount = items.reduce((total, item) => total + item.quantity, 0)
  const total = items.reduce((sum, item) => sum + item.price * item.quantity, 0)

  const value = useMemo(() => ({
    items,
    itemCount,
    total,
    addItem,
    setQuantity,
    setCustomization,
    removeItem,
    clearCart,
  }), [items, itemCount, total])

  return <CartContext.Provider value={value}>{children}</CartContext.Provider>
}

export function useCart() {
  const context = useContext(CartContext)
  if (!context) throw new Error('useCart must be used inside CartProvider')
  return context
}
