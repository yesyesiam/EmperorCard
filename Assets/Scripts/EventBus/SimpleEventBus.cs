using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static CardData;

public class SimpleEventBus
{
    public interface IEvent { }
    private class Subscription
    {
        public Delegate Callback;
        public int Priority;
    }
    private readonly Dictionary<Type, List<Subscription>> _events = new Dictionary<Type, List<Subscription>>();

    private struct QueuedEvent
    {
        public IEvent Data;
        public int GlobalPriority; // Приоритет выполнения относительно других типов
    }
    private static readonly List<QueuedEvent> _eventQueue = new();

    /// <summary>
    /// Подписка на событие.
    /// </summary>
    /// <param name="priority">Приоритет: чем выше, тем раньше вызовется (default: 0)</param>
    public void Subscribe<T>(Action<T> callback, int priority = 0) where T : IEvent
    {
        Type type = typeof(T);
        if (!_events.ContainsKey(type))
        {
            _events[type] = new List<Subscription>();
        }

        _events[type].Add(new Subscription { Callback = callback, Priority = priority });

        // Сортируем список по убыванию приоритета
        _events[type] = _events[type].OrderByDescending(s => s.Priority).ToList();
    }

    /// <summary>
    /// Отписка от события.
    /// </summary>
    public void Unsubscribe<T>(Action<T> callback) where T : IEvent
    {
        Type type = typeof(T);
        if (_events.ContainsKey(type))
        {
            _events[type].RemoveAll(s => s.Callback.Equals(callback));
        }
    }

    /// <summary>
    /// Публикация события. Вызывает обработчики согласно их приоритету.
    /// </summary>
    public void Publish<T>(T eventData) where T : IEvent
    {
        Type type = typeof(T);
        if (_events.ContainsKey(type))
        {
            // Создаем копию списка для безопасного вызова (если кто-то отпишется во время выполнения)
            var listeners = _events[type].ToList();
            foreach (var sub in listeners)
            {
                (sub.Callback as Action<T>)?.Invoke(eventData);
            }
        }
    }

    public void Raise<T>(T eventData, int globalPriority = 0) where T : IEvent
    {
        _eventQueue.Add(new QueuedEvent { Data = eventData, GlobalPriority = globalPriority });
    }

    // Метод для обработки всех накопленных событий (вызывать в Update или LateUpdate)
    public void ExecuteQueue()
    {
        if (_eventQueue.Count == 0) return;

        // Сортируем все события разных типов по их глобальному приоритету
        _eventQueue.Sort((a, b) => b.GlobalPriority.CompareTo(a.GlobalPriority));

        // Копируем очередь, чтобы избежать ошибок, если в процессе обработки добавятся новые события
        var processingQueue = new List<QueuedEvent>(_eventQueue);
        _eventQueue.Clear();

        foreach (var queuedEvent in processingQueue)
        {
            Type type = queuedEvent.Data.GetType();
            if (_events.TryGetValue(type, out var subs))
            {
                foreach (var sub in subs)
                {
                    sub.Callback.DynamicInvoke(queuedEvent.Data);
                }
            }
        }
    }


    public SimpleEventBus()
    {

    }

    private static SimpleEventBus _instance;

    public static SimpleEventBus Instance
    {
        get
        {
            if (_instance == null)
                _instance = new SimpleEventBus();

            return _instance;
        }
    }

    public Action LeftGame;
    //Player
    public Action PlayerDead;
    public Action PlayerWon;
    public Action NewGameStarted;
    public Action NewTurnStarted; // для того чтобы Бот реагировал

    public Action OnEnemyTurnEnded; // для уведомления игрока при его загрузке в уже готовую игру
    public Action<bool> OnTurnStatusChanged;

    public Action<CardType> OnMyCardRevealed;
    public Action<CardType> OnEnemyCardRevealed;

    public Action<CardType[], bool> OnMyDeckUpdated;
    public Action<int> OnEnemyDeckUpdated;

    public Action<int> OnPlayerCountChanged;
}

public struct TurnEndedEvent : SimpleEventBus.IEvent
{

}

public struct CardRevealedEvent : SimpleEventBus.IEvent
{
    public CardType card;
}
