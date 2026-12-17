namespace M37.SqlPerformance.Support
{
    /// <summary>
    /// Execution plans as SQL Server writes them (shortened: real ones have many more attributes
    /// and elements, which a reader must simply skip). Captured from queries on this module's
    /// database. Open one in SSMS (save as .sqlplan) to see the same plan as a picture.
    /// </summary>
    public static class SamplePlans
    {
        // SELECT COUNT(*) FROM dbo.Readings WHERE Status = @status, with @status sent as nvarchar.
        public const string ImplicitConversionScan = @"<?xml version=""1.0"" encoding=""utf-16""?>
<ShowPlanXML xmlns=""http://schemas.microsoft.com/sqlserver/2004/07/showplan"" Version=""1.564"" Build=""16.0.1000.6"">
  <BatchSequence><Batch><Statements>
    <StmtSimple StatementText=""SELECT COUNT(*) FROM dbo.Readings WHERE Status = @status"" StatementId=""1"" StatementType=""SELECT"">
      <QueryPlan DegreeOfParallelism=""1"" CachedPlanSize=""24"">
        <Warnings>
          <PlanAffectingConvert ConvertIssue=""Seek Plan"" Expression=""CONVERT_IMPLICIT(nvarchar(10),[CSharpCourse_M37].[dbo].[Readings].[Status],0)=[@status]"" />
        </Warnings>
        <RelOp NodeId=""0"" PhysicalOp=""Compute Scalar"" LogicalOp=""Compute Scalar"" EstimateRows=""1"">
          <ComputeScalar>
            <RelOp NodeId=""1"" PhysicalOp=""Stream Aggregate"" LogicalOp=""Aggregate"" EstimateRows=""1"">
              <StreamAggregate>
                <RelOp NodeId=""2"" PhysicalOp=""Index Scan"" LogicalOp=""Index Scan"" EstimateRows=""4000"">
                  <IndexScan Ordered=""false"" ForcedIndex=""false"" ForceScan=""false"" NoExpandHint=""false"" Storage=""RowStore"">
                    <Object Database=""[CSharpCourse_M37]"" Schema=""[dbo]"" Table=""[Readings]"" Index=""[IX_Readings_Status]"" IndexKind=""NonClustered"" Storage=""RowStore"" />
                  </IndexScan>
                </RelOp>
              </StreamAggregate>
            </RelOp>
          </ComputeScalar>
        </RelOp>
      </QueryPlan>
    </StmtSimple>
  </Statements></Batch></BatchSequence>
</ShowPlanXML>";

        // The dashboard query with an index on (MachineId) only: a seek, then a trip to the table
        // for every row (the Key Lookup), then a Sort that did not fit in its memory grant.
        public const string LookupAndSpilledSort = @"<?xml version=""1.0"" encoding=""utf-16""?>
<ShowPlanXML xmlns=""http://schemas.microsoft.com/sqlserver/2004/07/showplan"" Version=""1.564"" Build=""16.0.1000.6"">
  <BatchSequence><Batch><Statements>
    <StmtSimple StatementText=""SELECT ReadAt, Temperature FROM dbo.Readings WHERE MachineId = @machineId AND ReadAt &gt;= @from ORDER BY ReadAt"" StatementId=""1"" StatementType=""SELECT"">
      <QueryPlan DegreeOfParallelism=""1"">
        <RelOp NodeId=""0"" PhysicalOp=""Sort"" LogicalOp=""Sort"" EstimateRows=""1031"">
          <Warnings>
            <SpillToTempDb SpillLevel=""1"" SpilledThreadCount=""1"" />
          </Warnings>
          <Sort Distinct=""false"">
            <RelOp NodeId=""1"" PhysicalOp=""Nested Loops"" LogicalOp=""Inner Join"" EstimateRows=""1031"">
              <NestedLoops Optimized=""false"">
                <RelOp NodeId=""2"" PhysicalOp=""Index Seek"" LogicalOp=""Index Seek"" EstimateRows=""10000"">
                  <IndexScan Ordered=""true"" ScanDirection=""FORWARD"" ForcedIndex=""false"" ForceSeek=""false"" Storage=""RowStore"">
                    <Object Database=""[CSharpCourse_M37]"" Schema=""[dbo]"" Table=""[Readings]"" Index=""[IX_Readings_MachineId]"" IndexKind=""NonClustered"" Storage=""RowStore"" />
                  </IndexScan>
                </RelOp>
                <RelOp NodeId=""4"" PhysicalOp=""Clustered Index Seek"" LogicalOp=""Clustered Index Seek"" EstimateRows=""1"">
                  <IndexScan Lookup=""true"" Ordered=""true"" ScanDirection=""FORWARD"" ForcedIndex=""false"" Storage=""RowStore"">
                    <Object Database=""[CSharpCourse_M37]"" Schema=""[dbo]"" Table=""[Readings]"" Index=""[PK_Readings]"" TableReferenceId=""-1"" IndexKind=""Clustered"" Storage=""RowStore"" />
                  </IndexScan>
                </RelOp>
              </NestedLoops>
            </RelOp>
          </Sort>
        </RelOp>
      </QueryPlan>
    </StmtSimple>
  </Statements></Batch></BatchSequence>
</ShowPlanXML>";

        // The same query after exercise 3: one seek on a covering index, rows already in order.
        public const string CoveringSeek = @"<?xml version=""1.0"" encoding=""utf-16""?>
<ShowPlanXML xmlns=""http://schemas.microsoft.com/sqlserver/2004/07/showplan"" Version=""1.564"" Build=""16.0.1000.6"">
  <BatchSequence><Batch><Statements>
    <StmtSimple StatementText=""SELECT ReadAt, Temperature FROM dbo.Readings WHERE MachineId = @machineId AND ReadAt &gt;= @from ORDER BY ReadAt"" StatementId=""1"" StatementType=""SELECT"">
      <QueryPlan DegreeOfParallelism=""1"">
        <RelOp NodeId=""0"" PhysicalOp=""Index Seek"" LogicalOp=""Index Seek"" EstimateRows=""1031"">
          <IndexScan Ordered=""true"" ScanDirection=""FORWARD"" ForcedIndex=""false"" ForceSeek=""false"" Storage=""RowStore"">
            <Object Database=""[CSharpCourse_M37]"" Schema=""[dbo]"" Table=""[Readings]"" Index=""[IX_Readings_Dashboard]"" IndexKind=""NonClustered"" Storage=""RowStore"" />
          </IndexScan>
        </RelOp>
      </QueryPlan>
    </StmtSimple>
  </Statements></Batch></BatchSequence>
</ShowPlanXML>";

        // A staging table without any index (a heap) joined to the whole readings table.
        public const string HeapAndClusteredScans = @"<?xml version=""1.0"" encoding=""utf-16""?>
<ShowPlanXML xmlns=""http://schemas.microsoft.com/sqlserver/2004/07/showplan"" Version=""1.564"" Build=""16.0.1000.6"">
  <BatchSequence><Batch><Statements>
    <StmtSimple StatementText=""SELECT s.Code, r.Temperature FROM dbo.Staging AS s JOIN dbo.Readings AS r ON r.Id = s.ReadingId"" StatementId=""1"" StatementType=""SELECT"">
      <QueryPlan DegreeOfParallelism=""1"">
        <RelOp NodeId=""0"" PhysicalOp=""Hash Match"" LogicalOp=""Inner Join"" EstimateRows=""5000"">
          <Hash>
            <RelOp NodeId=""1"" PhysicalOp=""Table Scan"" LogicalOp=""Table Scan"" EstimateRows=""5000"">
              <TableScan Ordered=""false"" ForcedIndex=""false"" ForceScan=""false"" NoExpandHint=""false"" Storage=""RowStore"">
                <Object Database=""[CSharpCourse_M37]"" Schema=""[dbo]"" Table=""[Staging]"" IndexKind=""Heap"" Storage=""RowStore"" />
              </TableScan>
            </RelOp>
            <RelOp NodeId=""2"" PhysicalOp=""Clustered Index Scan"" LogicalOp=""Clustered Index Scan"" EstimateRows=""200000"">
              <IndexScan Ordered=""false"" ForcedIndex=""false"" ForceScan=""false"" NoExpandHint=""false"" Storage=""RowStore"">
                <Object Database=""[CSharpCourse_M37]"" Schema=""[dbo]"" Table=""[Readings]"" Index=""[PK_Readings]"" IndexKind=""Clustered"" Storage=""RowStore"" />
              </IndexScan>
            </RelOp>
          </Hash>
        </RelOp>
      </QueryPlan>
    </StmtSimple>
  </Statements></Batch></BatchSequence>
</ShowPlanXML>";
    }
}
