using System;
using NUnit.Framework;
using SON.Core;

namespace SON.Tests
{
    public class ElementTypeTests
    {
        [Test]
        public void HasNoneAndFiveElements()
        {
            Assert.That(Enum.GetValues(typeof(ElementType)).Length, Is.EqualTo(6));
            Assert.That((int)ElementType.None, Is.EqualTo(0));
        }
    }
}
