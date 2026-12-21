using System.Linq;
using Xrm.Workflow.Core.Model;
using Xunit;

namespace Xrm.Workflow.Core.Tests
{
    /// <summary>The library is shared by several tools loaded in the same process: it must stay free of any dependency.</summary>
    public class DependencyTests
    {
        [Fact]
        public void Library_references_only_netstandard()
        {
            var references = typeof(WorkflowModel).Assembly.GetReferencedAssemblies().Select(a => a.Name);

            Assert.Equal(new[] { "netstandard" }, references);
        }
    }
}
