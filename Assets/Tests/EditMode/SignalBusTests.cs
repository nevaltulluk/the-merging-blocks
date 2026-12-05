using MergingBlocks.Services.Signals;
using NUnit.Framework;

namespace MergingBlocks.Tests.EditMode
{
    public sealed class SignalBusTests
    {
        private readonly struct Scored
        {
            public readonly int Points;

            public Scored(int points) => Points = points;
        }

        [Test]
        public void Fire_ReachesPayloadAndNoArgSubscribers()
        {
            SignalBus bus = new SignalBus();
            int received = 0;
            int pinged = 0;

            bus.Subscribe<Scored>(s => received = s.Points);
            bus.Subscribe<Scored>(() => pinged++);
            bus.Fire(new Scored(7));

            Assert.AreEqual(7, received);
            Assert.AreEqual(1, pinged);
        }

        [Test]
        public void Unsubscribe_StopsDelivery()
        {
            SignalBus bus = new SignalBus();
            int calls = 0;
            void Handler(Scored _) => calls++;

            bus.Subscribe<Scored>(Handler);
            bus.Unsubscribe<Scored>(Handler);
            bus.Fire(new Scored(1));

            Assert.AreEqual(0, calls);
        }

        [Test]
        public void HandlerMayUnsubscribeItselfWhileBeingInvoked()
        {
            SignalBus bus = new SignalBus();
            int calls = 0;

            void Once(Scored _)
            {
                calls++;
                bus.Unsubscribe<Scored>(Once);
            }

            bus.Subscribe<Scored>(Once);
            bus.Fire(new Scored(1));
            bus.Fire(new Scored(1));

            Assert.AreEqual(1, calls);
        }

        [Test]
        public void Prune_KeepsPlainCSharpListeners()
        {
            SignalBus bus = new SignalBus();
            int calls = 0;

            bus.Subscribe<Scored>(_ => calls++);

            Assert.AreEqual(0, bus.PruneDeadSubscribers());
            bus.Fire(new Scored(1));
            Assert.AreEqual(1, calls);
        }
    }
}
