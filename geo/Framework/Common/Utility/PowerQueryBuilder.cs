using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    /// <summary>
    /// Helper class for constructing power queries
    /// </summary>
    public class PowerQueryBuilder
    {
        private StringBuilder current = new StringBuilder();
        private string currentresultname;

        private string EscapeName(string name)
        {   
            return $"#\"{name}\""; // good enough for our use.
        }

        public void Start(string resultname, string expr)
        {
            resultname = EscapeName(resultname);
            current.AppendLine("let");
            current.Append($"    {resultname} = {expr}");
            currentresultname = resultname;
        }
         
        public void Transform(string resultname, string function, string args)
        {
            resultname = EscapeName(resultname);
            current.AppendLine(",");
            current.Append($"    {resultname} = {function}({currentresultname}, {args})");
            currentresultname = resultname;
        }

        public void ExpandColumn(string name, params string[] cols)
        {
            var fieldlist = string.Join(", ", cols.Select(f => $"\"{f}\""));
            Transform($"Expanded {name}", "Table.ExpandRecordColumn", $"\"{name}\", {{{fieldlist}}}, {{{fieldlist}}}");
        }

        public void ExpandVectors(params string[] vectors)
        {
            //    #"Added Custom" = Table.AddColumn(#"Expanded Content", "Custom", each Table.FromColumns({[m1], [m2]})),
            var statcollist = vectors.Select(s => $"[{s}]");
            Transform("Expand Vectors (1/4)", "Table.AddColumn", $"\"Custom\", each Table.FromColumns({{{string.Join(", ", statcollist)}}})");

            //    #"Expanded Custom" = Table.ExpandTableColumn(#"Added Custom", "Custom", {"Column1", "Column2"}, {"Custom.Column1", "Custom.Column2"}),
            var defaultcols = vectors.Select((s, i) => $"\"Column{i + 1}\"");
            var tempcols = vectors.Select((s, i) => $"\"Custom.Column{i + 1}\"");
            Transform("Expand Vectors (2/4)", "Table.ExpandTableColumn", $"\"Custom\", {{{string.Join(", ", defaultcols)}}}, {{{string.Join(", ", tempcols)}}} ");

            //    #"Removed Columns" = Table.RemoveColumns(#"Expanded Custom",{"m1", "m2"}),
            var statcolnames = vectors.Select((s) => $"\"{s}\"");
            Transform("Expand Vectors (3/4)", "Table.RemoveColumns", $"{{{string.Join(", ", statcolnames)}}}");

            //    #"Renamed Columns" = Table.RenameColumns(#"Removed Columns",{{"Custom.Column1", "m1"}, {"Custom.Column2", "m2"}}),
            var renamepairs = Enumerable.Zip<string, string, string>(tempcols, statcolnames, (a, b) => $"{{{a}, {b}}}");
            Transform("Expand Vectors (4/4)", "Table.RenameColumns", $"{{{string.Join(",", renamepairs)}}}");
        }

        public void SortBy(params string[] cols)
        {
            var sortpairs = cols.Select((s) => $"{{\"{s}\", Order.Ascending}}");
            Transform("Sort", "Table.Sort", $"{{{string.Join(", ", sortpairs)}}}");
        }

        public void SetToNumberType(string resultname, params string[] cols)
        {
            var colnames = cols.Select((s) => $"\"{s}\"");
            //    #"Changed Type" = Table.TransformColumnTypes(#"Expand Metrics (4/4)",{{"finished", type number}, {"failed", type number}, {"started", type number}, {"load", Int64.Type}, {"Folder", type text}})
            var retypepairs = colnames.Select(a => $"{{{a}, type number}}");
            Transform(resultname, "Table.TransformColumnTypes", $"{{{string.Join(", ", retypepairs)}}}");
        }

        public override string ToString()
        {
            var sb = new StringBuilder(current.ToString());
            sb.AppendLine();
            sb.AppendLine("in");
            sb.AppendLine($"    {currentresultname}");
            return sb.ToString();
        }
    }
}
