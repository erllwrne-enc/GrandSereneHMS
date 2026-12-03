using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using HotelGrandSerene.CustomerModule.ucCustomerpnl;
using GrandSereneHotel.LoginModule;

namespace HotelGrandSerene.CustomerModule
{
    public partial class frmCustomerModule : Form
    {
        // Stores the existing Room Selection page so Checkout can return
        // to it without losing previously selected rooms.
        private ucRoomSelectionPage currentRoomPage;

        // Stores the currently logged-in customer's database ID.
        // Used when retrieving customer reservations and processing bookings.
        private int loggedInCustomerID = 0;

        // Checks whether a customer is logged in.
        // Used by the authentication checks throughout this form.
        private bool IsCustomerLoggedIn
        {
            get { return loggedInCustomerID > 0; }
        }


        public frmCustomerModule()
        {
            InitializeComponent();

            // Sets the greeting and date displayed by lblGreetings and lblCurrentDate.
            SetHeaderGreetingAndDate();

            // Loads ucCustomerpnlx into pnlMaindash.
            LoadCustomerPanel();

            // Updates btnLogout according to the customer's login status.
            UpdateAuthenticationButton();

            // Connects the form's Shown event to the initial customer login popup.
            this.Shown += frmCustomerModule_Shown;
        }

        // Handles the Shown event of frmCustomerModule.
        // Connected in the constructor; opens the customer login popup.
        private void frmCustomerModule_Shown(object sender, EventArgs e)
        {
            ShowCustomerLogin();
        }



        // methods for authentication and session 

        // Updates btnLogout to display Sign In or Logout
        // Called by the constructor, ShowCustomerLogin(), ResetCustomerSession(),
        // and CheckoutPage_AuthenticationRequired().
        private void UpdateAuthenticationButton()
        {
            if (IsCustomerLoggedIn)
            {
                btnLogout.Text = "Logout";
            }
            else
            {
                btnLogout.Text = "Sign In";
            }
        }

        // Opens frmCustomerLogin and retrieves the authenticated customer's ID.
        // Called by frmCustomerModule_Shown(), btnLogout_Click(), and btnOrderPage_Click().
        private void ShowCustomerLogin()
        {
            using (frmCustomerLogin loginForm = new frmCustomerLogin())
            {
                // Displays the login form as a modal popup.
                DialogResult result = loginForm.ShowDialog(this);

                if (result == DialogResult.OK)
                {
                    // Stores the authenticated customer's database ID.
                    loggedInCustomerID = loginForm.AuthenticatedCustomerID;
                }
            }

            // Updates the Sign In/Logout button after the login form closes.
            UpdateAuthenticationButton();
        }

        // Clears the customer's login session and previous room selection.
        // Called by btnLogout_Click() after the customer confirms logout.
        private void ResetCustomerSession()
        {
            loggedInCustomerID = 0;
            currentRoomPage = null;

            // Updates btnLogout and returns to the customer home page.
            UpdateAuthenticationButton();
            LoadCustomerPanel();
        }


        private void SetHeaderGreetingAndDate()
        {
            DateTime now = DateTime.Now;
            int hour = now.Hour;
            string greeting;

            if (hour >= 5 && hour < 12)
            {
                greeting = "Good Morning!";
            }
            else if (hour >= 12 && hour < 18)
            {
                greeting = "Good Afternoon!";
            }
            else
            {
                greeting = "Good Evening!";
            }

            lblGreetings.Text = greeting;
            lblCurrentDate.Text = now.ToString("dddd, MMMM dd, yyyy");
        }



        // Methods for navigation 


        // Loads a new ucCustomerpnlx into pnlMaindash.
        // Called by the constructor, ResetCustomerSession(), and ConfirmationPage_LobbyClicked().
        private void LoadCustomerPanel()
        {
            pnlMaindash.AutoScroll = true;
            pnlMaindash.Controls.Clear();

            // Creates the customer home page.
            ucCustomerpnlx customerUc = new ucCustomerpnlx();

            // Connects ucCustomerpnlx.BookNowClicked to CustomerUc_BookNowClicked().
            customerUc.BookNowClicked += CustomerUc_BookNowClicked;

            // Allows the home page to support vertical scrolling.
            customerUc.Dock = DockStyle.Top;

            pnlMaindash.Controls.Add(customerUc);
            customerUc.BringToFront();
        }

        // Displays the supplied UserControl inside pnlMaindash.
        // Called by the navigation buttons and booking workflow event handlers.
        private void LoadView(UserControl uc)
        {
            pnlMaindash.Controls.Clear();

            // Makes the selected UserControl fill the main dashboard panel.
            uc.Dock = DockStyle.Fill;

            pnlMaindash.Controls.Add(uc);
            uc.BringToFront();
        }



        // buttons for Navigation and event handlers 


        // Handles the Sign In/Logout button.
        // Connected to: btnLogout.Click in frmCustomerModule.Designer.cs.
        private void btnLogout_Click(object sender, EventArgs e)
        {
            // Opens the login form when the customer is browsing as a guest.
            if (!IsCustomerLoggedIn)
            {
                ShowCustomerLogin();
                return;
            }

            // Asks the authenticated customer to confirm logout.
            DialogResult result = MessageBox.Show(
                "Are you sure you want to log out?",
                "Confirm Logout",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result != DialogResult.Yes)
            {
                return;
            }

            // Clears the customer's session and returns to the home page.
            ResetCustomerSession();

            MessageBox.Show(
                "You have successfully logged out.",
                "Logout Successful",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }

        // Handles the Book a Room navigation button.
        // Connected to: btnBookRoomPage.Click in frmCustomerModule.Designer.cs.
        private void btnBookRoomPage_Click(object sender, EventArgs e)
        {
            // Creates a new customer home page.
            ucCustomerpnlx customerUc = new ucCustomerpnlx();

            // Connects ucCustomerpnlx.BookNowClicked to CustomerUc_BookNowClicked().
            customerUc.BookNowClicked += CustomerUc_BookNowClicked;

            // Displays the customer home page inside pnlMaindash.
            LoadView(customerUc);
        }

        // Handles the Reservations navigation button.
        // this is the resturant button
        // Also called by ConfirmationPage_ViewBookingClicked().
        private void btnReservationPage_Click(object sender, EventArgs e)
        {
            // Requires the customer to be logged in before viewing reservations.
            if (!IsCustomerLoggedIn)
            {
                MessageBox.Show(
                    "Please log in to view your reservations.",
                    "Login Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );

                return;
            }

            // Creates the customer's reservation page.
            ucCustomerReservation reservationPage = new ucCustomerReservation();

            // Loads reservations belonging to the authenticated customer.
            reservationPage.LoadReservations(loggedInCustomerID);

            // Displays ucCustomerReservation inside pnlMaindash.
            LoadView(reservationPage);
        }

        // Handles the Order Restaurant navigation button.
        // Connected to: btnOrderPage.Click in frmCustomerModule.Designer.cs.
        private void btnOrderPage_Click(object sender, EventArgs e)
        {
            // Requires authentication before accessing Room Service.
            if (!IsCustomerLoggedIn)
            {
                MessageBox.Show(
                    "Please log in before accessing Room Service.",
                    "Login Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );

                // Stops navigation if the customer cancels or closes login.
                if (!IsCustomerLoggedIn)
                {
                    return;
                }
            }

            // Creates the Restaurant Ordering page.
            ucFoodorder foodOrderPage = new ucFoodorder();

            // Passes the authenticated customer's ID to ucFoodorder.
            foodOrderPage.AuthenticatedCustomerID = loggedInCustomerID;

            // Checks whether the customer currently has an active reservation.
            if (!foodOrderPage.CheckActiveReservation())
            {
                MessageBox.Show(
                    "Room Service is available only to guests who are currently checked in.",
                    "Active Reservation Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );

                return;
            }

            // Displays ucFoodorder inside pnlMaindash.
            LoadView(foodOrderPage);
        }



        // This the workflow for booking 


        // Handles the BOOK NOW event raised by ucCustomerpnlx.
        // Connected through BookNowClicked in LoadCustomerPanel() and btnBookRoomPage_Click().
        // Creates ucRoomSelectionPage and transfers the customer's booking details.
        private void CustomerUc_BookNowClicked(object sender, EventArgs e)
        {
            // Gets the ucCustomerpnlx that raised the event.
            ucCustomerpnlx customerUc = sender as ucCustomerpnlx;

            if (customerUc == null)
            {
                return;
            }

            // Creates and stores the Room Selection page for reuse.
            currentRoomPage = new ucRoomSelectionPage(); // its in the top

            // Connects ucRoomSelectionPage.RoomSelected to RoomPage_RoomSelected().
            currentRoomPage.RoomSelected += RoomPage_RoomSelected;

            // Transfers the booking dates and guest counts from ucCustomerpnlx.
            currentRoomPage.SetBookingDetails(
                customerUc.CheckInDate,
                customerUc.CheckOutDate,
                customerUc.RoomsCount,
                customerUc.AdultsCount,
                customerUc.ChildrenCount
            );

            // Displays the Room Selection page.
            LoadView(currentRoomPage);
        }

        // Handles the RoomSelected event raised by ucRoomSelectionPage.
        // Connected in CustomerUc_BookNowClicked().
        // Creates ucCheckoutdetails and transfers the selected rooms and booking details.
        private void RoomPage_RoomSelected(object sender, EventArgs e)
        {
            // Gets the Room Selection page that raised the event.
            ucRoomSelectionPage roomPage = sender as ucRoomSelectionPage;

            if (roomPage == null)
            {
                return;
            }

            // Creates the Checkout page.
            ucCheckoutdetails checkoutPage = new ucCheckoutdetails();

            // Passes the customer's authentication status and database ID to checkout.
            checkoutPage.IsCustomerAuthenticated = IsCustomerLoggedIn;
            checkoutPage.AuthenticatedCustomerID = loggedInCustomerID;

            // Loads the customer's saved profile when already logged in.
            if (IsCustomerLoggedIn && loggedInCustomerID > 0)
            {
                checkoutPage.LoadCustomerProfile(loggedInCustomerID);
            }

            // Connects checkout events to their corresponding handlers in this form.
            checkoutPage.AddAnotherRoomClicked += CheckoutPage_AddAnotherRoomClicked;
            checkoutPage.BackToRoomSelectionClicked += CheckoutPage_BackToRoomSelectionClicked;
            checkoutPage.BookingConfirmed += CheckoutPage_BookingConfirmed;
            checkoutPage.AuthenticationRequired += CheckoutPage_AuthenticationRequired;

            // Transfers the selected rooms, dates, and guest count to checkout.
            checkoutPage.SetCheckoutDetails(
                roomPage.SelectedRooms,
                roomPage.CheckInDate,
                roomPage.CheckOutDate,
                roomPage.TotalGuests
            );

            // Displays the Checkout page.
            LoadView(checkoutPage);
        }

        // Handles the AddAnotherRoomClicked event raised by ucCheckoutdetails.
        // Connected in RoomPage_RoomSelected().
        // Returns to the existing Room Selection page without losing selected rooms.
        private void CheckoutPage_AddAnotherRoomClicked(object sender, EventArgs e)
        {
            if (currentRoomPage == null)
            {
                return;
            }

            // Prepares the existing Room Selection page for another room selection.
            currentRoomPage.PrepareToAddAnotherRoom();

            LoadView(currentRoomPage);
        }

        // Handles the BackToRoomSelectionClicked event raised by ucCheckoutdetails.
        // Connected in RoomPage_RoomSelected().
        // Returns to the existing Room Selection page.
        private void CheckoutPage_BackToRoomSelectionClicked(object sender, EventArgs e)
        {
            if (currentRoomPage == null)
            {
                return;
            }

            LoadView(currentRoomPage);
        }

        // Handles the BookingConfirmed event raised by ucCheckoutdetails.
        // Connected in RoomPage_RoomSelected().
        // Creates ucConfirmationPage and transfers the completed booking information.
        private void CheckoutPage_BookingConfirmed(object sender, EventArgs e)
        {
            // Gets the Checkout page that raised the event.
            ucCheckoutdetails checkoutPage = sender as ucCheckoutdetails;

            if (checkoutPage == null)
            {
                return;
            }

            // Creates the Booking Confirmation page.
            ucConfirmationPage confirmationPage = new ucConfirmationPage();

            // Connects the confirmation page's ViewBookingClicked and LobbyClicked events.
            confirmationPage.ViewBookingClicked += ConfirmationPage_ViewBookingClicked;
            confirmationPage.LobbyClicked += ConfirmationPage_LobbyClicked;

            // Transfers the booking information from checkout to confirmation.
            confirmationPage.SetConfirmationDetails(
                checkoutPage.ConfirmationCode,
                checkoutPage.CustomerFullName,
                checkoutPage.CustomerEmail,
                checkoutPage.StayDates,
                checkoutPage.RoomSummary,
                checkoutPage.AmountPaid
            );

            LoadView(confirmationPage);
        }

        // Handles the ViewBookingClicked event raised by ucConfirmationPage.
        // Connected in CheckoutPage_BookingConfirmed().
        // Opens the customer's Reservations page.
        private void ConfirmationPage_ViewBookingClicked(object sender, EventArgs e)
        {
            btnReservationPage_Click(sender, e);
        }

        // Handles the LobbyClicked event raised by ucConfirmationPage.
        // Connected in CheckoutPage_BookingConfirmed().
        // Returns the customer to the home page.
        private void ConfirmationPage_LobbyClicked(object sender, EventArgs e)
        {
            LoadCustomerPanel();
        }

        // Handles the AuthenticationRequired event raised by ucCheckoutdetails.
        // Connected in RoomPage_RoomSelected().
        // Opens frmCustomerLogin and updates checkout after successful authentication.
        private void CheckoutPage_AuthenticationRequired(object sender, EventArgs e)
        {
            // Opens the login popup while keeping the existing Checkout page loaded.
            using (frmCustomerLogin loginForm = new frmCustomerLogin())
            {
                DialogResult result = loginForm.ShowDialog(this);

                if (result == DialogResult.OK)
                {
                    // Stores the authenticated customer's database ID.
                    loggedInCustomerID = loginForm.AuthenticatedCustomerID;

                    // Gets the checkout page that requested authentication.
                    ucCheckoutdetails checkoutPage = sender as ucCheckoutdetails;

                    if (checkoutPage != null)
                    {
                        // Updates checkout authentication and loads the customer's profile.
                        checkoutPage.IsCustomerAuthenticated = true;
                        checkoutPage.AuthenticatedCustomerID = loggedInCustomerID;
                        checkoutPage.LoadCustomerProfile(loggedInCustomerID);
                    }
                }
            }

            // Updates btnLogout after the login attempt.
            UpdateAuthenticationButton();
        }





        private void lblCurrentDate_Click(object sender, EventArgs e) { }
        private void pnlMaindash_Paint(object sender, PaintEventArgs e) { }
        private void lblCurrentDate_Click_1(object sender, EventArgs e) { }
        private void guna2HtmlLabel1_Click(object sender, EventArgs e) { }
        private void frmCustomerModule_Load(object sender, EventArgs e) { }



    }
}

