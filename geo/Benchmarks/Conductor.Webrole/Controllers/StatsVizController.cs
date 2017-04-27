using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using GeoBenchmarks.Common;

namespace Conductor.Webrole.Controllers
{
    public class StatsVizController : Controller
    {
        // GET: StatsViz
        public ActionResult Index()
        {
            return View();
        }

        public ActionResult VizBenchmark(string benchmark = "hello")
        {
            
            return View();
        }
    }
}