using System;
using NUnit.Framework;
using SayMore.Utilities;

namespace SayMoreTests.Utilities
{
	[TestFixture]
	public class RetryHelperTests
	{
		/// ------------------------------------------------------------------------------------
		[Test]
		public void RetryOnceIfTransient_ActionSucceedsFirstTry_ReturnsResultWithoutWaiting()
		{
			var waitCount = 0;

			var result = RetryHelper.RetryOnceIfTransient(() => "success",
				e => true, () => waitCount++);

			Assert.AreEqual("success", result);
			Assert.AreEqual(0, waitCount);
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void RetryOnceIfTransient_TransientFailureThenSuccess_WaitsOnceAndReturnsSecondResult()
		{
			var waitCount = 0;
			var attempt = 0;

			var result = RetryHelper.RetryOnceIfTransient(() =>
			{
				attempt++;
				if (attempt == 1)
					throw new InvalidOperationException("transient");
				return "success";
			},
			e => true,
			() => waitCount++);

			Assert.AreEqual("success", result);
			Assert.AreEqual(1, waitCount);
			Assert.AreEqual(2, attempt);
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void RetryOnceIfTransient_FailureNotRecognizedAsTransient_ThrowsImmediatelyWithoutWaiting()
		{
			var waitCount = 0;

			var exception = Assert.Throws<InvalidOperationException>(() =>
				RetryHelper.RetryOnceIfTransient<string>(() => throw new InvalidOperationException("permanent"),
					e => false, () => waitCount++));

			Assert.AreEqual("permanent", exception.Message);
			Assert.AreEqual(0, waitCount);
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void RetryOnceIfTransient_TransientFailureOnBothAttempts_WaitsOnceThenThrowsSecondFailure()
		{
			var waitCount = 0;
			var attempt = 0;

			var exception = Assert.Throws<InvalidOperationException>(() =>
				RetryHelper.RetryOnceIfTransient<string>(() =>
				{
					attempt++;
					throw new InvalidOperationException($"failure {attempt}");
				},
				e => true,
				() => waitCount++));

			Assert.AreEqual("failure 2", exception.Message);
			Assert.AreEqual(1, waitCount);
			Assert.AreEqual(2, attempt);
		}
	}
}
