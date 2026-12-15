// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace System.Collections.Tests
{
    public class OrderedDictionary_IDictionary_NonGeneric_Tests : IDictionary_NonGeneric_Tests
    {
        #region IDictionary Helper Methods
        protected override bool Enumerator_Current_UndefinedOperation_Throws => false;
        protected override bool Enumerator_Empty_Current_UndefinedOperation_Throw => true;
        protected override bool Enumerator_Empty_UsesSingletonInstance => true;
        protected override bool Enumerator_Empty_ModifiedDuringEnumeration_ThrowsInvalidOperationException => false;
        protected override ModifyOperation ModifyEnumeratorThrows => ModifyOperation.Add | ModifyOperation.Insert | ModifyOperation.Remove | ModifyOperation.Clear;
        protected override bool SupportsSerialization => false;

        protected override IDictionary NonGenericIDictionaryFactory()
        {
            return new OrderedDictionary<string, string>();
        }

        /// <summary>
        /// Creates an object that is dependent on the seed given. The object may be either
        /// a value type or a reference type, chosen based on the value of the seed.
        /// </summary>
        protected override object CreateTKey(int seed)
        {
            int stringLength = seed % 10 + 5;
            Random rand = new Random(seed);
            byte[] bytes = new byte[stringLength];
            rand.NextBytes(bytes);
            return Convert.ToBase64String(bytes);
        }

        /// <summary>
        /// Creates an object that is dependent on the seed given. The object may be either
        /// a value type or a reference type, chosen based on the value of the seed.
        /// </summary>
        protected override object CreateTValue(int seed) => CreateTKey(seed);

        #endregion

        #region Ordering tests

        [Fact]
        public void ContainsValue_TracksOrderedMutations()
        {
            OrderedDictionary<int, int> dictionary = [];
            for (int i = 0; i < 129; i++)
                dictionary.Add(i, i + 1);

            dictionary.Insert(40, -1, 1000);
            dictionary.SetAt(41, -2, 1001);
            dictionary.RemoveAt(41);
            dictionary[-1] = 1002;
            dictionary.SetAt(0, 1003);
            dictionary.EnsureCapacity(512);
            dictionary.TrimExcess();

            Assert.True(dictionary.ContainsValue(1002));
            Assert.True(dictionary.ContainsValue(1003));
            Assert.False(dictionary.ContainsValue(1000));
            Assert.False(dictionary.ContainsValue(1001));
            Assert.False(dictionary.ContainsValue(41));
            Assert.Equal(40, ((IList<int>)dictionary.Values).IndexOf(1002));
            Assert.Equal(dictionary.Values, dictionary.Select(pair => pair.Value));

            dictionary.Clear();
            dictionary.Add(0, -1);
            Assert.False(dictionary.ContainsValue(1002));
            Assert.True(dictionary.ContainsValue(-1));
        }

        [Fact]
        public void ContainsValue_FloatingPointUsesDefaultEquality()
        {
            OrderedDictionary<int, float> singles = [];
            OrderedDictionary<int, double> doubles = [];
            for (int i = 0; i < 129; i++)
            {
                singles.Add(i, i + 1);
                doubles.Add(i, i + 1);
            }

            singles[101] = BitConverter.Int32BitsToSingle(unchecked((int)0xffc00001));
            doubles[101] = BitConverter.Int64BitsToDouble(0x7ff8000000000001);
            singles[121] = -0f;
            doubles[121] = -0d;

            Assert.True(singles.ContainsValue(float.NaN));
            Assert.True(doubles.ContainsValue(double.NaN));
            Assert.True(singles.ContainsValue(0f));
            Assert.True(doubles.ContainsValue(0d));
            Assert.False(singles.ContainsValue(-1f));
            Assert.False(doubles.ContainsValue(-1d));
            Assert.Equal(101, ((IList<float>)singles.Values).IndexOf(float.NaN));
            Assert.Equal(121, ((IList<double>)doubles.Values).IndexOf(0d));

            singles.RemoveAt(101);
            doubles.RemoveAt(101);
            Assert.False(singles.ContainsValue(float.NaN));
            Assert.False(doubles.ContainsValue(double.NaN));
        }

        [Fact]
        public void Ordering_AddInsertRemoveClear_ExpectedOrderResults()
        {
            OrderedDictionary<int, int> d = [];

            d.Add(1, 1);
            d.Add(2, 2);
            d.Add(3, 3);
            Assert.Equal(new[] { 1, 2, 3 }, d.Keys);
            Assert.Equal(new[] { 1, 2, 3 }, d.Values);
            Assert.Equal(new[] { KeyValuePair.Create(1, 1), KeyValuePair.Create(2, 2), KeyValuePair.Create(3, 3) }, d);

            d.Remove(2);
            Assert.Equal(new[] { 1, 3 }, d.Keys);
            Assert.Equal(new[] { 1, 3 }, d.Values);
            Assert.Equal(new[] { KeyValuePair.Create(1, 1), KeyValuePair.Create(3, 3) }, d);

            d.Add(4, 4);
            Assert.Equal(new[] { 1, 3, 4 }, d.Keys);
            Assert.Equal(new[] { 1, 3, 4 }, d.Values);
            Assert.Equal(new[] { KeyValuePair.Create(1, 1), KeyValuePair.Create(3, 3), KeyValuePair.Create(4, 4) }, d);

            d.Insert(0, 5, 5);
            Assert.Equal(new[] { 5, 1, 3, 4 }, d.Keys);
            Assert.Equal(new[] { 5, 1, 3, 4 }, d.Values);
            Assert.Equal(new[] { KeyValuePair.Create(5, 5), KeyValuePair.Create(1, 1), KeyValuePair.Create(3, 3), KeyValuePair.Create(4, 4) }, d);

            d.RemoveAt(2);
            Assert.Equal(new[] { 5, 1, 4 }, d.Keys);
            Assert.Equal(new[] { 5, 1, 4 }, d.Values);
            Assert.Equal(new[] { KeyValuePair.Create(5, 5), KeyValuePair.Create(1, 1), KeyValuePair.Create(4, 4) }, d);

            d.Add(6, 6);
            Assert.Equal(new[] { 5, 1, 4, 6 }, d.Keys);
            Assert.Equal(new[] { 5, 1, 4, 6 }, d.Values);
            Assert.Equal(new[] { KeyValuePair.Create(5, 5), KeyValuePair.Create(1, 1), KeyValuePair.Create(4, 4), KeyValuePair.Create(6, 6) }, d);

            d.Clear();
            Assert.Empty(d.Keys);
            Assert.Empty(d.Values);
            Assert.Empty(d);

            d.Add(7, 7);
            d.Add(9, 9);
            d.Add(8, 8);
            Assert.Equal(new[] { 7, 9, 8 }, d.Keys);
            Assert.Equal(new[] { 7, 9, 8 }, d.Values);
            Assert.Equal(new[] { KeyValuePair.Create(7, 7), KeyValuePair.Create(9, 9), KeyValuePair.Create(8, 8) }, d);
        }

        #endregion

        #region RemoveAt

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void RemoveAt_DoesNotExposeRemovedEntries(int index)
        {
            var comparer = EqualityComparer<int>.Create((x, y) => x == y, x => x % 2);
            var dictionary = new OrderedDictionary<int, int>(comparer) { { 1, 11 }, { 2, 22 }, { 3, 33 } };
            var expected = dictionary.ToList();
            int removedKey = expected[index].Key;

            dictionary.RemoveAt(index);
            expected.RemoveAt(index);
            Assert.Equal(expected, dictionary);
            Assert.False(dictionary.ContainsKey(removedKey));

            dictionary.Insert(index, 4, 44);
            expected.Insert(index, KeyValuePair.Create(4, 44));
            Assert.Equal(expected, dictionary);
            foreach (var entry in expected)
            {
                Assert.Equal(entry.Value, dictionary[entry.Key]);
            }
            Assert.False(dictionary.ContainsKey(removedKey));
        }

        #endregion

        #region IDictionary tests

        [Fact]
        public void IDictionary_NonGeneric_ItemSet_NullValueWhenDefaultValueIsNonNull()
        {
            IDictionary dictionary = new OrderedDictionary<string, int>();
            Assert.Throws<ArgumentNullException>(() => dictionary[GetNewKey(dictionary)] = null);
        }

        [Fact]
        public void IDictionary_NonGeneric_ItemGet_KeyOfWrongType()
        {
            IDictionary dictionary = new OrderedDictionary<string, string>();
            dictionary.Add("key", "value");
            Assert.Null(dictionary[42]);
            Assert.Null(dictionary[KeyValuePair.Create("key", "value")]);
        }

        [Fact]
        public void IDictionary_NonGeneric_ItemSet_KeyOfWrongType()
        {
            if (!IsReadOnly)
            {
                IDictionary dictionary = new OrderedDictionary<string, string>();
                AssertExtensions.Throws<ArgumentException>("key", () => dictionary[23] = CreateTValue(12345));
                Assert.Empty(dictionary);
            }
        }

        [Fact]
        public void IDictionary_NonGeneric_ItemSet_ValueOfWrongType()
        {
            if (!IsReadOnly)
            {
                IDictionary dictionary = new OrderedDictionary<string, string>();
                object missingKey = GetNewKey(dictionary);
                AssertExtensions.Throws<ArgumentException>("value", () => dictionary[missingKey] = 324);
                Assert.Empty(dictionary);
            }
        }

        [Fact]
        public void IDictionary_NonGeneric_Add_KeyOfWrongType()
        {
            if (!IsReadOnly)
            {
                IDictionary dictionary = new OrderedDictionary<string, string>();
                object missingKey = 23;
                AssertExtensions.Throws<ArgumentException>("key", () => dictionary.Add(missingKey, CreateTValue(12345)));
                Assert.Empty(dictionary);

                dictionary = new OrderedDictionary<string, int>();
                AssertExtensions.Throws<ArgumentNullException>("value", () => dictionary.Add("key", null));
                Assert.Empty(dictionary);
            }
        }

        [Fact]
        public void IDictionary_NonGeneric_Add_ValueOfWrongType()
        {
            if (!IsReadOnly)
            {
                IDictionary dictionary = new OrderedDictionary<string, string>();
                object missingKey = GetNewKey(dictionary);
                AssertExtensions.Throws<ArgumentException>("value", () => dictionary.Add(missingKey, 324));
                Assert.Empty(dictionary);
            }
        }

        [Fact]
        public void IDictionary_NonGeneric_Add_NullValueWhenDefaultTValueIsNonNull()
        {
            if (!IsReadOnly)
            {
                IDictionary dictionary = new OrderedDictionary<string, int>();
                object missingKey = GetNewKey(dictionary);
                Assert.Throws<ArgumentNullException>(() => dictionary.Add(missingKey, null));
                Assert.Empty(dictionary);
            }
        }

        [Fact]
        public void IDictionary_NonGeneric_Contains_KeyOfWrongType()
        {
            if (!IsReadOnly)
            {
                IDictionary dictionary = new OrderedDictionary<string, int>();
                Assert.False(dictionary.Contains(1));
            }
        }

        [Fact]
        public void IDictionary_NonGeneric_Remove_KeyOfWrongType()
        {
            if (!IsReadOnly)
            {
                IDictionary dictionary = new OrderedDictionary<string, int>();
                dictionary.Remove(1); // ignored
                Assert.Empty(dictionary);
            }
        }

        [Fact]
        public void CantAcceptDuplicateKeysFromSourceDictionary()
        {
            Dictionary<string, int> source = new Dictionary<string, int> { { "a", 1 }, { "A", 1 } };
            AssertExtensions.Throws<ArgumentException>("key", () => new OrderedDictionary<string, int>(source, StringComparer.OrdinalIgnoreCase));
        }

        [Theory]
        [MemberData(nameof(ValidCollectionSizes))]
        public override void IDictionary_NonGeneric_IDictionaryEnumerator_Current_AfterEndOfEnumerable_UndefinedBehavior(int count)
        {
            if (count != 0)
            {
                // Different undefined behavior for IDictionary.GetEnumerator when empty than for ICollection.GetEnumerator,
                // as the former doesn't use a singleton.
                base.IDictionary_NonGeneric_IDictionaryEnumerator_Current_AfterEndOfEnumerable_UndefinedBehavior(count);
            }
        }

        #endregion

        #region ICollection tests

        [Theory]
        [MemberData(nameof(ValidCollectionSizes))]
        public void ICollection_NonGeneric_CopyTo_ArrayOfIncorrectKeyValuePairType(int count)
        {
            ICollection collection = NonGenericICollectionFactory(count);
            KeyValuePair<string, int>[] array = new KeyValuePair<string, int>[count * 3 / 2];
            AssertExtensions.Throws<ArgumentException>("array", null, () => collection.CopyTo(array, 0));
        }

        [Theory]
        [MemberData(nameof(ValidCollectionSizes))]
        public void ICollection_NonGeneric_CopyTo_ArrayOfCorrectKeyValuePairType(int count)
        {
            ICollection collection = NonGenericICollectionFactory(count);
            KeyValuePair<string, string>[] array = new KeyValuePair<string, string>[count];
            collection.CopyTo(array, 0);
            int i = 0;
            foreach (object obj in collection)
            {
                Assert.Equal(array[i++], obj);
            }
        }

        #endregion
    }
}
