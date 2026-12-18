using System.Reflection;

namespace ECS.Utils;

/// <summary>
/// Base marker class for all reflection-based proxy types.
/// </summary>
internal abstract class Proxy
{
}

/// <summary>
/// Base class wrapping a named type resolved by reflection from an assembly.
/// </summary>
internal abstract class ClassProxy<TInstance>(TInstance instance) : Proxy
    where TInstance : class
{
    /// <summary>
    /// The underlying instance wrapped by this proxy.
    /// </summary>
    public TInstance Instance { get; } = instance;

    /// <summary>
    /// Gets the <see cref="Type"/> resolved from the assembly by name.
    /// </summary>
    public Type Type { get; } = instance.GetType();
}

/// <summary>
/// Abstract event proxy that tracks subscriber delegates by identity.
/// </summary>
internal abstract class RawEventProxy(Type type, string name, Type? genericAdapterType, object? conversor) : Proxy
{
    private static readonly Dictionary<RawEventProxy.DelegateKey, RawEventProxy.DelegateValue> _DELEGATES = [];

    /// <summary>
    /// The reflected <see cref="EventInfo"/> for the proxied event.
    /// </summary>
    protected readonly EventInfo _eventInfo = type
        .GetEvent(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
            ?? throw new InvalidOperationException($"{type.Name}.{name} event not found");

    /// <summary>
    /// Subscribes a delegate to the proxied event on the given instance.
    /// </summary>
    protected void RawAddEventHandler(object? instance, Delegate? subscriber)
    {
        if (subscriber == null)
            throw new InvalidOperationException("Subscriber cannot be null");

        var delegateKey = new DelegateKey
        {
            Delegate = subscriber,
            EventInfo = this._eventInfo,
            Instance = instance,
        };

        var delegateValue = RawEventProxy._DELEGATES.GetValueOrDefault(delegateKey);
        if (delegateValue.Occurrences == 0)
            delegateValue = new DelegateValue
            {
                Delegate = this.CreateDelegate(subscriber),
                Occurrences = 0
            };

        delegateValue.Occurrences += 1;
        RawEventProxy._DELEGATES[delegateKey] = delegateValue;

        this._eventInfo.AddEventHandler(instance, delegateValue.Delegate);
    }

    private Delegate CreateDelegate(Delegate subscriber)
    {
        if (this._eventInfo.EventHandlerType == null)
            throw new InvalidOperationException("The event handler type could not be resolved");

        if (subscriber.GetType() == this._eventInfo.EventHandlerType)
            return subscriber;

        var result = Delegate.CreateDelegate(this._eventInfo.EventHandlerType, subscriber.Target, subscriber.Method, false);
        if (result != null)
            return result;

        if (genericAdapterType == null)
            throw new InvalidOperationException("Cannot adapt the subscriber delegate: no generic adapter type was provided");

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
            throw new InvalidOperationException("Cannot adapt the subscriber delegate: no conversor was provided");

        var adapter = Activator.CreateInstance(adapterType, subscriber, conversor)
            ?? throw new InvalidOperationException($"Failed to create an instance of adapter type '{adapterType.Name}'");

        var invokeMethod = adapterType.GetMethod("Callback")
            ?? throw new InvalidOperationException($"The 'Callback' method was not found on adapter type '{adapterType.Name}'");

        result = Delegate.CreateDelegate(this._eventInfo.EventHandlerType, adapter, invokeMethod, false);
        if (result != null)
            return result;

        throw new InvalidOperationException("Failed to create a compatible delegate for the event handler");
    }

    /// <summary>
    /// Unsubscribes a delegate from the proxied event on the given instance.
    /// </summary>
    protected void RawRemoveEventHandler(object? instance, Delegate? subscriber)
    {
        if (subscriber == null)
            throw new InvalidOperationException("Subscriber cannot be null");

        var delegateKey = new DelegateKey
        {
            Delegate = subscriber,
            EventInfo = this._eventInfo,
            Instance = instance,
        };

        var delegateValue = RawEventProxy._DELEGATES.GetValueOrDefault(delegateKey);
        if (delegateValue.Occurrences == 0)
            return;

        delegateValue.Occurrences -= 1;
        RawEventProxy._DELEGATES[delegateKey] = delegateValue;

        this._eventInfo.RemoveEventHandler(instance, delegateValue.Delegate);
    }

    private readonly record struct DelegateKey
    {
        public required Delegate Delegate { get; init; }
        public required EventInfo EventInfo { get; init; }
        public required object? Instance { get; init; }
    }

    private record struct DelegateValue
    {
        public required Delegate Delegate { get; init; }
        public required uint Occurrences { get; set; }
    }
}

/// <summary>
/// Concrete event proxy for parameterless events.
/// </summary>
internal sealed class EventProxy(Type type, string name) : RawEventProxy(type, name, null, null)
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
/// Concrete event proxy for single-parameter events with optional conversion.
/// </summary>
internal sealed class EventProxy<TInput1>(Type type, string name, Func<object, TInput1>? conversor = null) : RawEventProxy(type, name, typeof(Adapter<>), conversor)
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
/// Abstract base proxy that resolves and holds a named method by reflection.
/// </summary>
internal abstract class RawMethodProxy(Type type, string name) : Proxy
{
    /// <summary>
    /// The reflected <see cref="MethodInfo"/> for the proxied method.
    /// </summary>
    protected readonly MethodInfo _methodInfo = type
      .GetMethod(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
          ?? throw new InvalidOperationException($"{type.Name}.{name} method not found");
}

/// <summary>
/// Reflection-based proxy for invoking a named void method on an instance.
/// </summary>
internal sealed class MethodProxy(Type type, string name) : RawMethodProxy(type, name)
{
    /// <summary>
    /// Synchronously invokes the proxied method on the given instance and returns its result.
    /// </summary>
    public void Execute(object? instance, params object?[] parameters) =>
        base._methodInfo.Invoke(instance, parameters);

    /// <summary>
    /// Asynchronously invokes the proxied method on the given instance and returns its result.
    /// </summary>
    public Task ExecuteAsync(object? instance, params object?[] parameters) =>
        (Task)base._methodInfo.Invoke(instance, parameters)!;
}

/// <summary>
/// Reflection-based proxy for invoking a named method with a typed return value.
/// </summary>
internal sealed class MethodProxy<TResult>(Type type, string name) : RawMethodProxy(type, name)
{
    private static readonly PropertyInfo _GET_RESULT = typeof(Task<TResult>)
        .GetProperty("Result", BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
            ?? throw new InvalidOperationException("Task.Result property not found");

    /// <summary>
    /// Synchronously invokes the proxied method on the given instance and returns its result.
    /// </summary>
    public TResult Execute(object? instance, params object?[] parameters) =>
        (TResult)base._methodInfo.Invoke(instance, parameters)!;

    /// <summary>
    /// Asynchronously invokes the proxied method on the given instance and returns its result.
    /// </summary>
    public async Task<TResult> ExecuteAsync(object? instance, params object?[] parameters)
    {
        var task = (Task)base._methodInfo.Invoke(instance, parameters)!;
        await task.ConfigureAwait(false);
        return (TResult)MethodProxy<TResult>._GET_RESULT.GetValue(task)!;
    }
}

/// <summary>
/// Reflection-based proxy for reading and writing a named property.
/// </summary>
internal sealed class PropertyProxy<TValue>(Type type, string name) : Proxy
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

/// <summary>
/// Reflection-based proxy for reading and writing a named field.
/// </summary>
internal sealed class FieldProxy<TValue>(Type type, string name) : Proxy
{
    private readonly FieldInfo _fieldInfo = type
        .GetField(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
            ?? throw new InvalidOperationException($"{type.Name}.{name} field not found");

    /// <summary>
    /// Retrieves the property value from the given instance.
    /// </summary>
    public TValue GetValue(object? instance) =>
        (TValue)this._fieldInfo.GetValue(instance)!;

    /// <summary>
    /// Sets the property value on the given instance.
    /// </summary>
    public void SetValue(object? instance, TValue value) =>
        this._fieldInfo.SetValue(instance, value);
}