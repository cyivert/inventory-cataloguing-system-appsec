/*
 * FILE : HomeController.cs
 * PROJECT : Secure Client–Server Application
 * PROGRAMMER : Cy Iver Torrefranca
 * DESCRIPTION : This file contains the HomeController class, which is responsible for handling requests to the home page and error page 
 * of the inventory cataloguing system application. It uses ASP.NET Core MVC framework to manage routing and views.
 */

using System.Diagnostics;
using inventory_cataloguing_system.Models;
using Microsoft.AspNetCore.Mvc;

namespace inventory_cataloguing_system.Controllers
{
    /*
     * CLASS : HomeController
     * DESCRIPTION : Handles the application root and error display.
     */
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> logger;

        //
        // FUNCTION : HomeController()
        // DESCRIPTION : This just initializes the HomeController with a logger via dependency injection. The logger can be used to log information and errors related to the home page and error handling.
        // PARAMETERS : 
        // ILogger<HomeController> logger - the logger used for logging information and errors related to the home page and error handling, which can help developers track important events and diagnose issues in the application.
        // RETURNS : n/a
        //
        public HomeController(ILogger<HomeController> logger)
        {
            this.logger = logger;
            return;
        }

        //
        // FUNCTION : Index()
        // DESCRIPTION : Index is the default action for the home page. It checks if the user is authenticated and redirects them to the Residence index page if they are, or displays the home page view if they are not.
        // PARAMETERS : n/a
        // RETURNS :
        // return result - an IActionResult that either redirects authenticated users to the Residence index page or renders the home page view for unauthenticated users, providing a starting point for users when they access the application.
        //
        public IActionResult Index()
        {
            IActionResult result;

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                result = RedirectToAction("Index", "Residence");
            }
            else
            {
                result = View();
            }

            return result;
        }

        //
        // FUNCTION : Error()
        // DESCRIPTION : Display the shared error page with the current request ID so developers can correlate the failure in server logs. ResponseCache is disabled — error pages must never be cached.
        // PARAMETERS : n/a
        // RETURNS :
        // return result - an IActionResult that renders the error view with an ErrorViewModel containing the current request ID, allowing developers to correlate the failure in server logs and ensuring
        //                 that error pages are not cached for security and accuracy reasons.
        //
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            ErrorViewModel errorViewModel = new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            };

            IActionResult result = View(errorViewModel);
            return result;
        }
    }
}

