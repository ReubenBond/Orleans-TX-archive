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
