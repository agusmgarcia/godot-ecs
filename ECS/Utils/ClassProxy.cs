using System.Reflection;

namespace ECS.Utils;

/// <summary>
/// Base class wrapping a named type resolved by reflection from an assembly.
/// </summary>
internal abstract class ClassProxy(Assembly assembly, string name)
{
    /// <summary>
    /// Gets the <see cref="Type"/> resolved from the assembly by name.
    /// </summary>
    public Type Type { get; } = assembly
        .GetType(name)
            ?? throw new InvalidOperationException($"{name} type not found");

    /// <summary>
    /// Abstract event proxy that tracks subscriber delegates by identity.
    /// </summary>
    protected abstract class RawEventProxy(Type type, string name, Type? genericAdapterType, object? conversor)
    {
        protected readonly EventInfo _eventInfo = type
            .GetEvent(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                ?? throw new InvalidOperationException($"{type.Name}.{name} event not found");

        private readonly Dictionary<Delegate, Stack<Delegate>> _delegates = [];

        /// <summary>
        /// Subscribes a delegate to the proxied event on the given instance.
        /// </summary>
        protected void RawAddEventHandler(object? instance, Delegate? subscriber)
        {
            if (subscriber == null)
                throw new InvalidOperationException("Subscriber cannot be null.");

            var handler = this._delegates.GetValueOrDefault(subscriber)?.ElementAt(0)
                ?? this.CreateDelegate(subscriber);

            if (!this._delegates.TryGetValue(subscriber, out var handlers))
                handlers = [];

            handlers.Push(handler);
            this._delegates[subscriber] = handlers;

            this._eventInfo.AddEventHandler(instance, handler);
        }

        private Delegate CreateDelegate(Delegate subscriber)
        {
            if (this._eventInfo.EventHandlerType == null)
                throw new InvalidOperationException("The event handler type could not be resolved.");

            if (subscriber.GetType() == this._eventInfo.EventHandlerType)
                return subscriber;

            var result = Delegate.CreateDelegate(this._eventInfo.EventHandlerType, subscriber.Target, subscriber.Method, false);
            if (result != null)
                return result;

            if (genericAdapterType == null)
                throw new InvalidOperationException("Cannot adapt the subscriber delegate: no generic adapter type was provided.");

            var adapterType = genericAdapterType.MakeGenericType(
                subscriber
                    .GetType()
                    .GetMethod("Invoke")
                    ?.GetParameters()
                    .Concat(this._eventInfo.EventHandlerType.GetMethod("Invoke")?.GetParameters() ?? [])
                    .Select(p => p.ParameterType)
                    .ToArray() ?? []
            );

            if (conversor == null)
                throw new InvalidOperationException("Cannot adapt the subscriber delegate: no conversor was provided.");

            var adapter = Activator.CreateInstance(adapterType, subscriber, conversor)
                ?? throw new InvalidOperationException($"Failed to create an instance of adapter type '{adapterType.Name}'.");

            var invokeMethod = adapterType.GetMethod("Callback")
                ?? throw new InvalidOperationException($"The 'Callback' method was not found on adapter type '{adapterType.Name}'.");

            result = Delegate.CreateDelegate(this._eventInfo.EventHandlerType, adapter, invokeMethod, false);
            if (result != null)
                return result;

            throw new InvalidOperationException("Failed to create a compatible delegate for the event handler.");
        }

        /// <summary>
        /// Unsubscribes a delegate from the proxied event on the given instance.
        /// </summary>
        protected void RawRemoveEventHandler(object? instance, Delegate? subscriber)
        {
            if (subscriber == null)
                throw new InvalidOperationException("Subscriber cannot be null.");

            var handlers = this._delegates.GetValueOrDefault(subscriber);
            if (handlers == null)
                return;

            var handler = handlers.Pop();
            if (handlers.Count == 0)
                this._delegates.Remove(subscriber);

            this._eventInfo.RemoveEventHandler(instance, handler);
        }
    }

    /// <summary>
    /// Concrete event proxy for parameterless events.
    /// </summary>
    protected sealed class EventProxy(Type type, string name) : RawEventProxy(type, name, null, null)
    {
        /// <summary>
        /// Subscribes an <see cref="Action"/> to the proxied event on the given instance.
        /// </summary>
        public void AddEventHandler(object? instance, Action? subscriber) =>
            base.RawAddEventHandler(instance, subscriber);

        /// <summary>
        /// Unsubscribes an <see cref="Action"/> from the proxied event on the given instance.
        /// </summary>
        public void RemoveEventHandler(object? instance, Action? subscriber) =>
            base.RawRemoveEventHandler(instance, subscriber);
    }

    /// <summary>
    /// Concrete event proxy for single-parameter events with optional input conversion.
    /// </summary>
    protected sealed class EventProxy<TInput1>(Type type, string name, Func<object, TInput1>? conversor = null) : RawEventProxy(type, name, typeof(Adapter<>), conversor)
    {
        /// <summary>
        /// Subscribes an <see cref="Action{T}"/> to the proxied event on the given instance.
        /// </summary>
        public void AddEventHandler(object? instance, Action<TInput1>? subscriber) =>
            base.RawAddEventHandler(instance, subscriber);

        /// <summary>
        /// Unsubscribes an <see cref="Action{T}"/> from the proxied event on the given instance.
        /// </summary>
        public void RemoveEventHandler(object? instance, Action<TInput1>? subscriber) =>
            base.RawRemoveEventHandler(instance, subscriber);

        private sealed class Adapter<TRealInput1>(Action<TInput1> callback, Func<object, TInput1> conversor)
        {
            public void Callback(TRealInput1 input1) =>
                callback(conversor(input1!));
        }
    }

    /// <summary>
    /// Reflection-based proxy for invoking a named method with a typed return value.
    /// </summary>
    protected sealed class MethodProxy<TResult>(Type type, string name)
    {
        private readonly MethodInfo _methodInfo = type
            .GetMethod(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                ?? throw new InvalidOperationException($"{type.Name}.{name} method not found");

        private readonly PropertyInfo _getResult = typeof(Task<TResult>)
            .GetProperty("Result", BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                ?? throw new InvalidOperationException("Task.Result property not found");

        /// <summary>
        /// Synchronously invokes the proxied method on the given instance and returns its result.
        /// </summary>
        public TResult Execute(object? instance, params object?[] parameters) =>
            (TResult)this._methodInfo.Invoke(instance, parameters)!;

        /// <summary>
        /// Asynchronously invokes the proxied method on the given instance and returns its result.
        /// </summary>
        public async Task<TResult> ExecuteAsync(object? instance, params object?[] parameters)
        {
            var task = (Task)this._methodInfo.Invoke(instance, parameters)!;
            await task.ConfigureAwait(false);
            return (TResult)this._getResult.GetValue(task)!;
        }
    }

    /// <summary>
    /// Reflection-based proxy for reading and writing a named property with a typed value.
    /// </summary>
    protected sealed class PropertyProxy<TValue>(Type type, string name)
    {
        private readonly PropertyInfo _propertyInfo = type
            .GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                ?? throw new InvalidOperationException($"{type.Name}.{name} property not found");

        /// <summary>
        /// Retrieves the property value from the given instance.
        /// </summary>
        public TValue GetValue(object? instance) =>
            (TValue)this._propertyInfo.GetValue(instance)!;

        /// <summary>
        /// Sets the property value on the given instance.
        /// </summary>
        public void SetValue(object? instance, TValue value) =>
            this._propertyInfo.SetValue(instance, value);
    }
}