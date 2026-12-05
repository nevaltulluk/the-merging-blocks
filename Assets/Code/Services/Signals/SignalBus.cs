using System;
using System.Collections.Generic;
using UnityEngine;

namespace MergingBlocks.Services.Signals
{
    // Type-keyed publish/subscribe. Gameplay fires facts ("a blast happened", "the level was won") and
    // presentation - HUD, audio, popups - subscribes, so neither side holds a reference to the other.
    //
    // Signals are readonly structs, so firing one allocates nothing.
    public sealed class SignalBus
    {
        private readonly Dictionary<Type, List<object>> _handlers = new();
        private readonly Dictionary<Type, List<Action>> _noArgHandlers = new();
        private readonly List<Type> _emptied = new();

        public void Subscribe<T>(Action<T> handler) => Add(_handlers, typeof(T), handler);

        // For listeners that only care that something happened, not about its payload.
        public void Subscribe<T>(Action handler) => Add(_noArgHandlers, typeof(T), handler);

        public void Unsubscribe<T>(Action<T> handler) => Remove(_handlers, typeof(T), handler);

        public void Unsubscribe<T>(Action handler) => Remove(_noArgHandlers, typeof(T), handler);

        public void Fire<T>(T signal)
        {
            Type type = typeof(T);

            // Snapshot, so a handler may unsubscribe itself (or subscribe another) while being invoked.
            if (_handlers.TryGetValue(type, out List<object> withArgs))
            {
                foreach (object handler in withArgs.ToArray())
                {
                    ((Action<T>)handler).Invoke(signal);
                }
            }

            if (_noArgHandlers.TryGetValue(type, out List<Action> noArgs))
            {
                foreach (Action handler in noArgs.ToArray())
                {
                    handler.Invoke();
                }
            }
        }

        public void Fire<T>() where T : struct => Fire(default(T));

        // The bus lives in the root scope and outlives every scene, so a handler on an object that has
        // since been destroyed would keep being invoked. Wiping the bus on scene load would also throw
        // away genuinely persistent listeners, and "a feature silently stopped working" is far harder
        // to find than the leak. So only provably dead handlers go, and each one is named in the log.
        public int PruneDeadSubscribers() => Prune(_handlers) + Prune(_noArgHandlers);

        private static void Add<THandler>(Dictionary<Type, List<THandler>> channel, Type type, THandler handler)
        {
            if (!channel.TryGetValue(type, out List<THandler> list))
            {
                list = new List<THandler>();
                channel[type] = list;
            }

            list.Add(handler);
        }

        private static void Remove<THandler>(Dictionary<Type, List<THandler>> channel, Type type, THandler handler)
        {
            if (!channel.TryGetValue(type, out List<THandler> list))
            {
                return;
            }

            list.Remove(handler);

            if (list.Count == 0)
            {
                channel.Remove(type);
            }
        }

        private int Prune<THandler>(Dictionary<Type, List<THandler>> channel) where THandler : class
        {
            int removed = 0;
            _emptied.Clear();

            foreach (KeyValuePair<Type, List<THandler>> entry in channel)
            {
                List<THandler> handlers = entry.Value;

                for (int i = handlers.Count - 1; i >= 0; i--)
                {
                    if (!IsDead(handlers[i] as Delegate, out string owner))
                    {
                        continue;
                    }

                    Debug.LogWarning($"[{nameof(SignalBus)}] {owner} was destroyed without unsubscribing from " +
                                     $"{entry.Key.Name}. Unsubscribe in OnDestroy.");
                    handlers.RemoveAt(i);
                    removed++;
                }

                if (handlers.Count == 0)
                {
                    _emptied.Add(entry.Key);
                }
            }

            foreach (Type type in _emptied)
            {
                channel.Remove(type);
            }

            _emptied.Clear();
            return removed;
        }

        // Only a destroyed UnityEngine.Object is provably dead. A plain C# listener or a static handler
        // is assumed deliberate, which is what keeps persistent subscribers alive across scene loads.
        private static bool IsDead(Delegate handler, out string owner)
        {
            owner = null;

            // ReferenceEquals, not ==: a destroyed object is still alive to the CLR but compares equal to
            // null under Unity's operator, and that difference is the whole signal here.
            UnityEngine.Object unityOwner = handler?.Target as UnityEngine.Object;
            if (ReferenceEquals(unityOwner, null) || unityOwner != null)
            {
                return false;
            }

            owner = $"{handler.Target.GetType().Name}.{handler.Method.Name}";
            return true;
        }
    }
}
