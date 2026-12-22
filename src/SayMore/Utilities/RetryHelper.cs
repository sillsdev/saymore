using System;
using static SIL.Code.RetryUtility;
using static System.Threading.Thread;

namespace SayMore.Utilities
{
	public static class RetryHelper
	{		
		/// <summary>
		/// Invokes <paramref name="action"/>. If that throws an exception that
		/// <paramref name="shouldRetry"/> accepts, waits <paramref name="retryDelayMs"/> 
		/// milliseconds and tries <paramref name="action"/> again, up to 
		/// <paramref name="maxRetryAttempts"/> times in all, letting an exception from the final
		/// attempt propagate.
		/// </summary>
		/// <remarks>ENHANCE: Consider making this an overload in
		/// <see cref="SIL.Code.RetryUtility"/></remarks>
		public static T Retry<T>(Func<T> action, Func<Exception, bool> shouldRetry, 
			int retryDelayMs = kDefaultRetryDelay, int maxRetryAttempts = 2)
		{
			return Retry(action, shouldRetry, () => Sleep(retryDelayMs), maxRetryAttempts);
		}

		/// <summary>
		/// Invokes <paramref name="action"/>. If that throws an exception that
		/// <paramref name="shouldRetry"/> accepts, calls <paramref name="wait"/> and tries
		/// <paramref name="action"/> again, up to <paramref name="maxRetryAttempts"/> times
		/// in all, letting an exception from the final attempt propagate.
		/// </summary>
		/// <remarks>ENHANCE: Consider making this an overload in
		/// <see cref="SIL.Code.RetryUtility"/></remarks>
		public static T Retry<T>(Func<T> action, Func<Exception, bool> shouldRetry, Action wait,
			int maxRetryAttempts = 2)
		{
			for (var attempt = 1; ; attempt++)
			{
				try
				{
					return action();
				}
				catch (Exception e) when (attempt < maxRetryAttempts && shouldRetry(e))
				{
					wait();
				}
			}
		}
	}
}
