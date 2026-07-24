using System;
using System.Collections.Generic;

namespace RPG.Core
{
    public static class EventBus
    {
        static readonly Dictionary<Type, Delegate> _handlers = new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler)
        {
            var t = typeof(T);
            _handlers.TryGetValue(t, out var d);
            _handlers[t] = (Action<T>)d + handler;
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            var t = typeof(T);
            if (!_handlers.TryGetValue(t, out var d)) return;
            var nd = (Action<T>)d - handler;
            if (nd == null) _handlers.Remove(t); else _handlers[t] = nd;
        }

        public static void Publish<T>(T payload)
        {
            if (_handlers.TryGetValue(typeof(T), out var d))
                ((Action<T>)d)?.Invoke(payload);
        }
    }
}
