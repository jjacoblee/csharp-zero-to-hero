using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace M37.SqlPerformance.Exercises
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
            throw new NotImplementedException("TODO");
        }
    }
}
