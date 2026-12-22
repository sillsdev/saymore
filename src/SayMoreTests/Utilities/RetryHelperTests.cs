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
		public void Retry_ActionSucceedsFirstTry_ReturnsResultWithoutWaiting()
		{
			var waitCount = 0;

			var result = RetryHelper.Retry(() => "success",
				e => true, () => waitCount++);

			Assert.AreEqual("success", result);
			Assert.AreEqual(0, waitCount);
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void Retry_FailureThenSuccessWithinMaxAttempts_WaitsAndReturnsLaterResult()
		{
			var waitCount = 0;
			var attempt = 0;

			var result = RetryHelper.Retry(() =>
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
		public void Retry_FailureNotAcceptedByShouldRetry_ThrowsImmediatelyWithoutWaiting()
		{
			var waitCount = 0;

			var exception = Assert.Throws<InvalidOperationException>(() =>
				RetryHelper.Retry<string>(() => throw new InvalidOperationException("permanent"),
					e => false, () => waitCount++));

			Assert.AreEqual("permanent", exception.Message);
			Assert.AreEqual(0, waitCount);
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void Retry_FailureOnEveryAttempt_WaitsUpToMaxAttemptsThenThrowsFinalFailure()
		{
			var waitCount = 0;
			var attempt = 0;

			var exception = Assert.Throws<InvalidOperationException>(() =>
				RetryHelper.Retry<string>(() =>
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

		/// ------------------------------------------------------------------------------------
		[Test]
		public void Retry_MaxAttemptsGreaterThanTwo_RetriesUntilMaxAttemptsReached()
		{
			var waitCount = 0;
			var attempt = 0;

			var exception = Assert.Throws<InvalidOperationException>(() =>
				RetryHelper.Retry<string>(() =>
				{
					attempt++;
					throw new InvalidOperationException($"failure {attempt}");
				},
				e => true,
				() => waitCount++,
				4));

			Assert.AreEqual("failure 4", exception.Message);
			Assert.AreEqual(3, waitCount);
			Assert.AreEqual(4, attempt);
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void Retry_WithRetryDelayOverload_FailureThenSuccess_RetriesAndReturnsLaterResult()
		{
			var attempt = 0;

			var result = RetryHelper.Retry(() =>
			{
				attempt++;
				if (attempt == 1)
					throw new InvalidOperationException("transient");
				return "success";
			},
			e => true,
			retryDelayMs: 1);

			Assert.AreEqual("success", result);
			Assert.AreEqual(2, attempt);
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void Retry_WithRetryDelayOverload_ConsistentFailure_ThrowsAfterLimitReached()
		{
			var attempt = 0;

			var exception = Assert.Throws<InvalidOperationException>(() =>
				RetryHelper.Retry<string>(() =>
				{
					attempt++;
					throw new InvalidOperationException($"failure {attempt}");
				},
				e => true,
				retryDelayMs: 1,
				maxRetryAttempts: 1));

			Assert.AreEqual("failure 1", exception.Message);
			Assert.AreEqual(1, attempt);
		}
	}
}
