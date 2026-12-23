using System;
using NUnit.Framework;
using SayMore;

namespace SayMoreTests
{
	/// ----------------------------------------------------------------------------------------
	[TestFixture]
	public class ProgramAnalyticsShutdownTests
	{
		/// ------------------------------------------------------------------------------------
		[Test]
		public void SafelyFlushAnalytics_FlushActionThrows_DoesNotPropagate()
		{
			Assert.DoesNotThrow(() =>
				Program.SafelyFlushAnalytics(() => throw new NullReferenceException()));
		}
	}
}
