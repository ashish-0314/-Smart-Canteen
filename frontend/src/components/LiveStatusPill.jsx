import { useRealtime } from '../context/RealtimeContext.jsx'

const labels = {
  connected: 'Live updates',
  connecting: 'Connecting…',
  reconnecting: 'Reconnecting…',
  disconnected: 'Auto-refresh fallback',
}

export default function LiveStatusPill() {
  const { connectionState } = useRealtime()
  return (
    <span className={`live-pill live-pill-${connectionState}`} title="Real-time SignalR connection status">
      <span className="live-dot" aria-hidden="true" />
      {labels[connectionState] || 'Live'}
    </span>
  )
}
