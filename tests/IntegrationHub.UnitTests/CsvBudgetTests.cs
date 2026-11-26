using IntegrationHub.Application;

namespace IntegrationHub.UnitTests;
public class CsvBudgetTests
{
    [Fact] public void ManyTinyRowsFailBeforeUnboundedMaterialization() => Assert.Throws<ArgumentException>(() => new TransformationEngine().Parse("id\n" + string.Concat(Enumerable.Repeat("x\n", 10_002)), "CSV"));
    [Fact] public void ExcessColumnsFailInsideTokenizer() => Assert.Throws<ArgumentException>(() => new TransformationEngine().Parse(string.Join(',', Enumerable.Range(0, 257).Select(x => "c" + x)), "CSV"));
    [Fact] public void SingleHugeCellIsBounded() => Assert.Throws<ArgumentException>(() => new TransformationEngine().Parse("id\n" + new string('x', 100_001), "CSV"));
}
