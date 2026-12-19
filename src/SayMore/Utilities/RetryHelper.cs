using System;

namespace SayMore.Utilities
{
	public static class RetryHelper
	{
		/// <summary>
		/// Invokes <paramref name="action"/>. If it throws an exception that
		/// <paramref name="shouldRetry"/> recognizes as transient, calls
		/// <paramref name="wait"/> once and then tries <paramref name="action"/> exactly
		/// one more time, letting any exception from that second attempt propagate.
		/// </summary>
		public static T RetryOnceIfTransient<T>(Func<T> action, Func<Exception, bool> shouldRetry, Action wait)
		{
			try
			{
				return action();
			}
			catch (Exception e) when (shouldRetry(e))
			{
				wait();
				return action();
			}
		}
	}
}
