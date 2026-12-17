using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SON.Tests
{
    public class RuntimeSmokeTests
    {
        [UnityTest]
        public IEnumerator PhysicsRunsAt60Hz()
        {
            yield return new WaitForFixedUpdate();
            Assert.That(Time.fixedDeltaTime, Is.EqualTo(1f / 60f).Within(1e-5f));
        }
    }
}
