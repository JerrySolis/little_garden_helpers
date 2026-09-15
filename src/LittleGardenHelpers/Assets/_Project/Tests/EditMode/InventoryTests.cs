using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// Items held between harvest and sale. Same refusal rule as the wallet:
    /// taking more than is there returns false and leaves every count alone.
    /// </summary>
    public class InventoryTests
    {
        // Fixture ids, not the real item ids - those arrive with docs/ECONOMY.md.
        private const string FixtureItem = "fixture-item-a";
        private const string OtherFixtureItem = "fixture-item-b";

        [Test]
        public void NewInventory_IsEmpty()
        {
            var inventory = new Inventory();

            Assert.AreEqual(0, inventory.CountOf(FixtureItem));
            Assert.AreEqual(0, inventory.Stacks.Count);
        }

        [Test]
        public void Add_SameItemTwice_StacksIntoOneEntry()
        {
            var inventory = new Inventory();

            Assert.IsTrue(inventory.Add(FixtureItem, 2));
            Assert.IsTrue(inventory.Add(FixtureItem, 3));

            Assert.AreEqual(5, inventory.CountOf(FixtureItem));
            Assert.AreEqual(1, inventory.Stacks.Count);
        }

        [Test]
        public void Add_DifferentItems_KeepsSeparateCountsInArrivalOrder()
        {
            var inventory = new Inventory();

            inventory.Add(FixtureItem, 1);
            inventory.Add(OtherFixtureItem, 4);

            Assert.AreEqual(1, inventory.CountOf(FixtureItem));
            Assert.AreEqual(4, inventory.CountOf(OtherFixtureItem));
            Assert.AreEqual(FixtureItem, inventory.Stacks[0].ItemId);
            Assert.AreEqual(OtherFixtureItem, inventory.Stacks[1].ItemId);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Add_NonPositiveCount_RefusesAndChangesNothing(int count)
        {
            var inventory = new Inventory();
            inventory.Add(FixtureItem, 2);

            Assert.IsFalse(inventory.Add(FixtureItem, count));
            Assert.AreEqual(2, inventory.CountOf(FixtureItem));
        }

        [TestCase(null)]
        [TestCase("")]
        public void Add_MissingItemId_Refuses(string itemId)
        {
            var inventory = new Inventory();

            Assert.IsFalse(inventory.Add(itemId, 1));
            Assert.AreEqual(0, inventory.Stacks.Count);
        }

        [Test]
        public void TryRemove_Available_TakesThatManyAndReturnsTrue()
        {
            var inventory = new Inventory();
            inventory.Add(FixtureItem, 5);

            Assert.IsTrue(inventory.TryRemove(FixtureItem, 2));
            Assert.AreEqual(3, inventory.CountOf(FixtureItem));
        }

        [Test]
        public void TryRemove_EverythingHeld_DropsTheEmptyStack()
        {
            // An empty stack left behind would show as "0 tomatoes" in a list.
            var inventory = new Inventory();
            inventory.Add(FixtureItem, 2);

            Assert.IsTrue(inventory.TryRemove(FixtureItem, 2));
            Assert.AreEqual(0, inventory.CountOf(FixtureItem));
            Assert.AreEqual(0, inventory.Stacks.Count);
        }

        [Test]
        public void TryRemove_MoreThanHeld_RefusesAndChangesNothing()
        {
            var inventory = new Inventory();
            inventory.Add(FixtureItem, 2);
            inventory.Add(OtherFixtureItem, 1);

            Assert.IsFalse(inventory.TryRemove(FixtureItem, 3));
            Assert.AreEqual(2, inventory.CountOf(FixtureItem));
            Assert.AreEqual(1, inventory.CountOf(OtherFixtureItem));
            Assert.AreEqual(2, inventory.Stacks.Count);
        }

        [Test]
        public void TryRemove_ItemNeverHeld_Refuses()
        {
            var inventory = new Inventory();

            Assert.IsFalse(inventory.TryRemove(FixtureItem, 1));
        }

        [TestCase(0)]
        [TestCase(-2)]
        public void TryRemove_NonPositiveCount_RefusesRatherThanAdding(int count)
        {
            var inventory = new Inventory();
            inventory.Add(FixtureItem, 2);

            Assert.IsFalse(inventory.TryRemove(FixtureItem, count));
            Assert.AreEqual(2, inventory.CountOf(FixtureItem));
        }

        [Test]
        public void CountOf_NullId_IsZeroWithoutThrowing()
        {
            var inventory = new Inventory();
            inventory.Add(FixtureItem, 1);

            Assert.AreEqual(0, inventory.CountOf(null));
        }
    }
}
