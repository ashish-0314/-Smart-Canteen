import { useState } from 'react'
import { FiCoffee } from 'react-icons/fi'

export default function FoodImage({ src, name }) {
  const [failed, setFailed] = useState(false)

  if (!src || failed) {
    return <div className="food-image food-image-fallback" aria-label={`${name} image unavailable`}><FiCoffee aria-hidden="true" /></div>
  }

  return <img className="food-image" src={src} alt={name} loading="lazy" onError={() => setFailed(true)} />
}
