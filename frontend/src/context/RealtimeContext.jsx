import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react'
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { useAuth } from './AuthContext.jsx'

const RealtimeContext = createContext(null)

function resolveHubUrl() {
  const configured = (import.meta.env.VITE_HUB_URL || '').trim().replace(/\/+$/, '')
  if (!configured) return '/hubs/orders'
  return configured.endsWith('/orders') ? configured : `${configured}/orders`
}

const trackedEvents = [
  'OrderCreated',
  'OrderStatusChanged',
  'QueueUpdated',
  'DashboardStatsChanged',
  'NotificationReceived',
]

export function RealtimeProvider({ children }) {
  const { accessToken } = useAuth()
  const [connectionState, setConnectionState] = useState('disconnected')
  const connectionRef = useRef(null)
  const listenersRef = useRef(new Map())
  const guestOrdersRef = useRef(new Map())

  const emit = useCallback((eventName, payload) => {
    const callbacks = listenersRef.current.get(eventName)
    if (!callbacks) return
    callbacks.forEach((callback) => {
      try {
        callback(payload)
      } catch {
        // Keep other listeners unaffected if one handler throws.
      }
    })
  }, [])

  const rejoinGuestOrders = useCallback(async (connection) => {
    for (const [orderId, guestToken] of guestOrdersRef.current.entries()) {
      try {
        await connection.invoke('JoinGuestOrder', orderId, guestToken)
      } catch {
        // Ignore stale or revoked guest order tokens.
      }
    }
  }, [])

  useEffect(() => {
    let active = true
    const connection = new HubConnectionBuilder()
      .withUrl(resolveHubUrl(), {
        accessTokenFactory: () => accessToken || '',
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(LogLevel.Warning)
      .build()

    connectionRef.current = connection
    setConnectionState('connecting')

    trackedEvents.forEach((eventName) => {
      connection.on(eventName, (payload) => emit(eventName, payload))
    })

    connection.onreconnecting(() => active && setConnectionState('reconnecting'))
    connection.onreconnected(() => {
      if (!active) return
      setConnectionState('connected')
      rejoinGuestOrders(connection)
      emit('Reconnected', {})
    })
    connection.onclose(() => active && setConnectionState('disconnected'))

    connection.start()
      .then(() => {
        if (!active) return
        setConnectionState('connected')
        rejoinGuestOrders(connection)
      })
      .catch(() => {
        if (active) setConnectionState('disconnected')
      })

    return () => {
      active = false
      connectionRef.current = null
      connection.stop().catch(() => {})
    }
  }, [accessToken, emit, rejoinGuestOrders])

  const subscribe = useCallback((eventName, handler) => {
    if (!listenersRef.current.has(eventName)) {
      listenersRef.current.set(eventName, new Set())
    }
    const set = listenersRef.current.get(eventName)
    set.add(handler)
    return () => {
      set.delete(handler)
    }
  }, [])

  const joinGuestOrder = useCallback(async (orderId, guestToken) => {
    if (!orderId || !guestToken) return
    guestOrdersRef.current.set(orderId, guestToken)
    const connection = connectionRef.current
    if (connection && connection.state === 'Connected') {
      try {
        await connection.invoke('JoinGuestOrder', orderId, guestToken)
      } catch {
        // Reconnect flow or polling fallback handles transient failures.
      }
    }
  }, [])

  const value = useMemo(() => ({
    connectionState,
    subscribe,
    joinGuestOrder,
  }), [connectionState, subscribe, joinGuestOrder])

  return <RealtimeContext.Provider value={value}>{children}</RealtimeContext.Provider>
}

export function useRealtime() {
  const context = useContext(RealtimeContext)
  if (!context) throw new Error('useRealtime must be used inside RealtimeProvider')
  return context
}
