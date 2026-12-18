using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace M37.SqlPerformance.Solutions
{
    /// <summary>
    /// An execution plan is XML. SSMS draws it as pictures; on a server, in a log or in Query Store
    /// you get the XML. This reads one and lists the things a senior looks for first.
    /// </summary>
    public static class PlanReader
    {
        private static readonly XNamespace Ns = "http://schemas.microsoft.com/sqlserver/2004/07/showplan";

        // EXERCISE 4: Return the problems in 'planXml', as text, in this order:
        //   1. Every <PlanAffectingConvert> warning:  "Implicit conversion: " + its Expression attribute.
        //   2. Then every <RelOp> element, in document order:
        //      - PhysicalOp "Table Scan":                 "Table Scan on [Readings]"
        //      - PhysicalOp "Index Scan" or
        //        "Clustered Index Scan":                  "Index Scan on [Readings].[IX_Name]" (its PhysicalOp, Table, Index)
        //      - a RelOp whose <IndexScan> has Lookup="true" or "1"
        //        (drawn as "Key Lookup" in SSMS):         "Key Lookup on [Readings]"
        //      - PhysicalOp "Sort":                       "Sort", or "Sort, spilled to tempdb" when the
        //                                                 RelOp has a <SpillToTempDb> warning inside it
        //      Anything else (seeks, joins, aggregates) is not listed.
        //   The table and index names are the Table and Index attributes of the <Object> element
        //   inside the RelOp's own <IndexScan> or <TableScan>. Every element is in the showplan
        //   namespace: use Ns + "RelOp", not just "RelOp".
        public static List<string> FindProblems(string planXml)
        {
            var plan = XDocument.Parse(planXml);
            var problems = new List<string>();

            foreach (var convert in plan.Descendants(Ns + "PlanAffectingConvert"))
            {
                problems.Add("Implicit conversion: " + (string)convert.Attribute("Expression"));
            }

            foreach (var op in plan.Descendants(Ns + "RelOp"))
            {
                var physical = (string)op.Attribute("PhysicalOp");
                var access = op.Elements(Ns + "IndexScan").Concat(op.Elements(Ns + "TableScan")).FirstOrDefault();
                var obj = access == null ? null : access.Element(Ns + "Object");
                var table = obj == null ? "" : (string)obj.Attribute("Table");
                var index = obj == null ? "" : (string)obj.Attribute("Index");
                var lookup = access == null ? null : (string)access.Attribute("Lookup");

                if (lookup == "true" || lookup == "1")
                {
                    problems.Add("Key Lookup on " + table);
                }
                else if (physical == "Table Scan")
                {
                    problems.Add("Table Scan on " + table);
                }
                else if (physical == "Index Scan" || physical == "Clustered Index Scan")
                {
                    problems.Add(physical + " on " + table + "." + index);
                }
                else if (physical == "Sort")
                {
                    var spilled = op.Elements(Ns + "Warnings").Elements(Ns + "SpillToTempDb").Any();
                    problems.Add(spilled ? "Sort, spilled to tempdb" : "Sort");
                }
            }

            return problems;
        }
    }
}
