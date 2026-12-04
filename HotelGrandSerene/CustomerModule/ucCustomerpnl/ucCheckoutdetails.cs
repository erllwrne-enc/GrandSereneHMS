using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;
using GrandSereneHotel.DatabaseAccess;

namespace HotelGrandSerene.CustomerModule.ucCustomerpnl
{
    public partial class ucCheckoutdetails : UserControl
    {
        // Notifies frmCustomerModule when the customer
        // clicks the Add another room button.
        public event EventHandler AddAnotherRoomClicked;
        // Notifies frmCustomerModule when the customer clicks (Back to room selection button)
        public event EventHandler BackToRoomSelectionClicked;
        // Notifies frmCustomerModule when a booking has been saved successfully.
        public event EventHandler BookingConfirmed;
        // Notifies frmCustomerModule that the customer must log in
        // before continuing with the booking confirmation process.
        public event EventHandler AuthenticationRequired;
        // Stores whether the customer has successfully logged in.
        // frmCustomerModule will update this property after authentication.
        public bool IsCustomerAuthenticated { get; set; } = false;
        // Stores the database ID of the authenticated customer.
        // This ID will connect the customer's account to their reservations.
        public int AuthenticatedCustomerID { get; set; } = 0;

        // Information passed to the confirmation page.
        public string ConfirmationCode { get; private set; }
        public string CustomerFullName { get; private set; }
        public string CustomerEmail { get; private set; }
        public string StayDates { get; private set; }
        public string RoomSummary { get; private set; }
        public decimal AmountPaid { get; private set; }
        // Stores the payment method selected by the customer.
        private string selectedPaymentMethod = "";
        // Stores the customer's selected payment amount option.
        private string selectedPaymentOption = "";
        // Stores the complete booking amount.
        private decimal checkoutTotal = 0m;

        // Stores the amount required for the 30% deposit.
        private decimal depositAmount = 0m;

        // Stores the total number of guests for the reservation.
        private int totalGuests = 0;

        // Stores the selected physical rooms for database insertion.
        private List<SelectedRoomInfo> selectedRoomsForBooking = new List<SelectedRoomInfo>();

        // Stores the customer's check-in date.
        private DateTime bookingCheckInDate;

        // Stores the customer's check-out date.
        private DateTime bookingCheckOutDate;


        public ucCheckoutdetails()
        {
            InitializeComponent();

            // Connect the Add another room button to its Click handler.
            guna2Button6.Click += guna2Button6_Click;

            // Payment button: runs customer information validation.
            guna2Button7.Click += guna2Button7_Click;

            // Connect the Card Number textbox to its KeyPress event.
            guna2TextBox10.KeyPress += guna2TextBox10_KeyPress;

            // Connect the CVV textbox to its KeyPress event.
            guna2TextBox12.KeyPress += guna2TextBox12_KeyPress;

            // Connect the Expiration Date textbox to its KeyPress event.
            guna2TextBox11.KeyPress += guna2TextBox11_KeyPress;

            // Connect the Credit/debit card button.
            guna2Button4.Click += guna2Button4_Click;

            // Connect the Online banking button.
            guna2Button5.Click += guna2Button5_Click;

            // Connect the Back button to its Click event (Back to room selection button)
            guna2Button2.Click += guna2Button2_Click;

            // Connect the 30% Deposit button.
            guna2Button1.Click += guna2Button1_Click;

            // Connect the Full Payment button.
            guna2Button3.Click += guna2Button3_Click;

            // INGNORE NYO ITO AND DONT TOUCH IT THIS JUST TO MAKE SURE NA YUNG EVENTS WILL WOKM NG E-ERROR EH
        }


        // Receives the selected rooms and booking dates from the Room Selection page. (this for select this room for details)
        public void SetCheckoutDetails(List<SelectedRoomInfo> selectedRooms, DateTime checkIn, DateTime checkOut, int guests)
        {
            // Save the total guest count for the database reservation.
            totalGuests = guests;

            // Preserve the selected rooms and booking dates for confirmation.
            selectedRoomsForBooking = new List<SelectedRoomInfo>(selectedRooms);
            bookingCheckInDate = checkIn;
            bookingCheckOutDate = checkOut;

            // Calculate the number of nights.
            int numberOfNights = (checkOut - checkIn).Days;

            // Prepare a string to display all selected rooms.
            // Stores the name and physical room number of every selected room.
            List<string> roomDetails = new List<string>();

            // Store the total price of all selected rooms per night.
            decimal subtotalPerNight = 0;

            // Loop through all selected physical rooms.
            foreach (SelectedRoomInfo room in selectedRooms)
            {
                // Add the room name and actual room number to the summary.
                roomDetails.Add($"{room.RoomName} - Room {room.RoomNumber}");

                // Add this room's nightly price to the subtotal.
                subtotalPerNight += room.PricePerNight;
            }
            // Combine the selected rooms into separate lines for the checkout label.
            string roomSummary = string.Join("<br/>", roomDetails);

            // Adjust the checkout layout based on the number of selected rooms.
            AdjustCheckoutLayout(selectedRooms.Count); // Connected to: AdjustCheckoutLayout() below. (this for the design in right)

            // Calculate the total room cost for the entire stay.
            decimal subtotal = subtotalPerNight * numberOfNights;

            // Calculate 12% tax.
            decimal tax = subtotal * 0.12m;

            // Set the service fee to the existing ₱30 displayed in your design.
            decimal serviceFee = 30m;

            // Calculate the final amount.
            decimal total = subtotal + tax + serviceFee;

            // Save the total so other methods can use it. 
            checkoutTotal = total;

            // Calculate the required 30% deposit.
            depositAmount = checkoutTotal * 0.30m;

            // Display the updated deposit amount.
            guna2HtmlLabel10.Text = $"₱{depositAmount:N2}";

            // Display the complete payment amount.
            guna2HtmlLabel13.Text = $"₱{checkoutTotal:N2}";

            // Reset the payment option whenever checkout details are loaded.
            // The customer must choose Deposit or Full Payment again.
            selectedPaymentOption = "";

            // Remove the selection highlight from both payment buttons.
            guna2Button1.FillColor = Color.WhiteSmoke;
            guna2Button3.FillColor = Color.WhiteSmoke;

            // Show a message instead of displaying an amount prematurely.
            guna2Button7.Text = "Select payment option";

            // Display the selected room information.
            guna2HtmlLabel16.Text = roomSummary;

            // Display the booking dates and number of nights.
            guna2HtmlLabel17.Text =
                $"{checkIn:MMM dd, yyyy} - {checkOut:MMM dd, yyyy} " +
                $"· {numberOfNights} Nights";

            // Display the room subtotal.
            guna2HtmlLabel21.Text = $"₱{subtotal:N2}";

            // Display the tax amount.
            guna2HtmlLabel22.Text = $"₱{tax:N2}";

            // Display the service fee.
            guna2HtmlLabel23.Text = $"₱{serviceFee:N2}";

            // Display the final total.
            guna2HtmlLabel25.Text = $"₱{total:N2}";
        }


 

        // Loads the saved personal information and address of the authenticated customer from the CUSTOMER table.
        public void LoadCustomerProfile(int customerID)
        {
            // Stop if the supplied CustomerID is invalid.
            if (customerID <= 0)
            {
                return;
            }

            try
            {
                // Create a connection using the existing DatabaseHelper.
                using (SqlConnection connection = DatabaseHelper.GetConnection())
                {
                    // Open the SQL Server connection.
                    connection.Open();

                    // Retrieve the customer's personal information and saved address.
                    string query = @"
                        SELECT
                            FirstName,
                            LastName,
                            ContactNumber,
                            Email,
                            Address
                        FROM dbo.CUSTOMER
                        WHERE CustomerID = @CustomerID;";

                    // Prepare the SQL command.
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        // Pass the authenticated customer's ID safely.
                        command.Parameters.Add("@CustomerID", SqlDbType.Int)
                            .Value = customerID;

                        // Execute the query and read the customer record.
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            // Check whether the customer record exists.
                            if (reader.Read())
                            {
                                // Load the saved first name.
                                guna2TextBox1.Text = reader["FirstName"].ToString();

                                // Load the saved last name.
                                guna2TextBox2.Text = reader["LastName"].ToString();

                                // Load the saved contact number.
                                guna2TextBox5.Text =
                                    reader["ContactNumber"] == DBNull.Value
                                    ? ""
                                    : reader["ContactNumber"].ToString();

                                // Load the saved email address.
                                guna2TextBox4.Text = reader["Email"].ToString();

                                // Retrieve the saved complete address.
                                string savedAddress =
                                    reader["Address"] == DBNull.Value
                                    ? ""
                                    : reader["Address"].ToString();

                                // Separate the address using the commas
                                // inserted by string.Join() when saving.
                                string[] addressParts = savedAddress.Split(',');

                                // Load the street address.
                                guna2TextBox6.Text =
                                    addressParts.Length > 0
                                    ? addressParts[0].Trim()
                                    : "";

                                // Load the city.
                                guna2TextBox9.Text =
                                    addressParts.Length > 1
                                    ? addressParts[1].Trim()
                                    : "";

                                // Load the province or region.
                                guna2TextBox3.Text =
                                    addressParts.Length > 2
                                    ? addressParts[2].Trim()
                                    : "";

                                // Load the ZIP or postal code.
                                guna2TextBox7.Text =
                                    addressParts.Length > 3
                                    ? addressParts[3].Trim()
                                    : "";

                                // Load the country.
                                guna2ComboBox3.Text =
                                    addressParts.Length > 4
                                    ? addressParts[4].Trim()
                                    : "";
                            }
                            else
                            {
                                // Notify the user if the customer record cannot be found.
                                MessageBox.Show(
                                    "Customer information could not be found.",
                                    "Customer Profile",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Warning);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Display any database or connection error.
                MessageBox.Show(
                    "Unable to load customer information.\n\n" + ex.Message,
                    "Profile Loading Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }




        // Purpose? Adjust the checkout UI when multiple rooms are selected IGNORE THIS IT DOES WHAT IT EXPLAIN
        private void AdjustCheckoutLayout(int numberOfRooms) // this is that methode inside SetCheckoutDetails() (for the design in right)
        {
            int extraHeight = Math.Max(0, numberOfRooms - 1) * 44;
            guna2HtmlLabel16.AutoSize = false;
            guna2HtmlLabel16.Width = guna2Panel7.ClientSize.Width - guna2HtmlLabel16.Left - 13;
            guna2HtmlLabel16.Height = numberOfRooms * 44;
            guna2HtmlLabel17.Top = 86 + extraHeight;
            guna2HtmlLabel18.Top = 112 + extraHeight;
            guna2HtmlLabel21.Top = 112 + extraHeight;
            guna2HtmlLabel19.Top = 142 + extraHeight;
            guna2HtmlLabel22.Top = 142 + extraHeight; // WHAT EVER YOU DO DONT TOUCH THIS
            guna2HtmlLabel20.Top = 174 + extraHeight; // BECAUSE I DONT KNOW WHAT IT DOES
            guna2HtmlLabel23.Top = 174 + extraHeight;
            guna2HtmlLabel24.Top = 211 + extraHeight;
            guna2HtmlLabel25.Top = 211 + extraHeight;
            guna2Button6.Top = 263 + extraHeight;
            guna2Panel7.Height = 328 + extraHeight;
            guna2Panel4.Top = 715 + extraHeight;
            guna2Button7.Top = 804 + extraHeight;
            guna2HtmlLabel26.Top = guna2Button7.Bottom + 5;
        } // DONT TOUCH IT WILL DESTROY THE SYSTEM FR


        // this method is for checking the info users input basically all in one 
        private bool ValidateCustomerInformation() // long ass methode
        {
            // Check if First Name is empty or contains only spaces.
            if (string.IsNullOrWhiteSpace(guna2TextBox1.Text))
            {
                // Show a warning if First Name is missing.
                MessageBox.Show("Please enter your First Name.",
                    "Missing Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                // Focus the First Name textbox.
                guna2TextBox1.Focus();

                // Stop validation because the field is incomplete.
                return false;
            }

            // Check if Last Name is empty.
            if (string.IsNullOrWhiteSpace(guna2TextBox2.Text))
            {
                MessageBox.Show("Please enter your Last Name.",
                    "Missing Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                guna2TextBox2.Focus();
                return false;
            }

            // Check if Email Address is empty.
            if (string.IsNullOrWhiteSpace(guna2TextBox4.Text))
            {
                MessageBox.Show("Please enter your Email Address.",
                    "Missing Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                guna2TextBox4.Focus();
                return false;
            }
            // Check whether the email has a valid format.
            try
            {
                var email = new System.Net.Mail.MailAddress(guna2TextBox4.Text);

                // Reject the input if it does not match the entered address.
                if (email.Address != guna2TextBox4.Text.Trim())
                {
                    throw new FormatException();
                }
            }
            catch (FormatException)
            {
                // Show a warning when the email format is invalid.
                MessageBox.Show(
                    "Please enter a valid Email Address.",
                    "Invalid Email",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                // Return the cursor to the Email textbox.
                guna2TextBox4.Focus();

                // Stop validation.
                return false;
            }



            // Get the additional guest email and remove surrounding spaces.
            string additionalEmail = guna2TextBox8.Text.Trim();

            // Only validate the email if the customer entered something.
            if (!string.IsNullOrWhiteSpace(additionalEmail))
            {
                try
                {
                    // Check whether the entered text has a valid email format.
                    var email = new System.Net.Mail.MailAddress(additionalEmail);

                    // Reject the input if it doesn't match the entered address.
                    if (email.Address != additionalEmail)
                    {
                        throw new FormatException();
                    }
                }
                catch (FormatException)
                {
                    // Display a warning when the email format is invalid.
                    MessageBox.Show(
                        "Please enter a valid Additional Guest Email.",
                        "Invalid Email",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    // Return focus to the Additional Guest Email textbox.
                    guna2TextBox8.Focus();

                    // Stop validation because the email is invalid.
                    return false;
                }
            }




            // Check if Mobile Phone is empty.
            if (string.IsNullOrWhiteSpace(guna2TextBox5.Text))
            {
                MessageBox.Show("Please enter your Mobile Phone.",
                    "Missing Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                guna2TextBox5.Focus();
                return false;
            }

            // Get the mobile number and remove any spaces around it.
            string mobileNumber = guna2TextBox5.Text.Trim();

            // Check if the number starts with 09 and contains 11 digits,
            // or starts with +639 and contains 13 characters.
            bool isValidMobile =
                System.Text.RegularExpressions.Regex.IsMatch(
                    mobileNumber,
                    @"^(09\d{9}|\+639\d{9})$");

            // Reject the mobile number if it doesn't match either format.
            if (!isValidMobile)
            {
                // Show a warning when the mobile number is invalid.
                MessageBox.Show(
                    "Please enter a valid Philippine mobile number.\nExample: 09171234567 or +639171234567",
                    "Invalid Mobile Number",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                // Return the cursor to the Mobile Phone textbox.
                guna2TextBox5.Focus();

                // Stop validation because the mobile number is invalid.
                return false;
            }

            // Validate card information only when Credit/Debit Card is selected.
            if (selectedPaymentMethod == "Credit/Debit Card")
            {
                // Get the card number and remove surrounding spaces.
                string cardNumber = guna2TextBox10.Text.Trim();

                // Remove spaces between the card number digits.
                string cleanCardNumber = cardNumber.Replace(" ", "");

                // Check whether the cleaned number contains exactly 16 digits.
                bool isValidCardNumber =
                    System.Text.RegularExpressions.Regex.IsMatch(
                        cleanCardNumber,
                        @"^\d{16}$");

                // Reject the card number if it is invalid.
                if (!isValidCardNumber)
                {
                    // Display a warning for an invalid card number.
                    MessageBox.Show(
                        "Please enter a valid 16-digit card number.",
                        "Invalid Card Number",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    // Return focus to the Card Number textbox.
                    guna2TextBox10.Focus();

                    // Stop validation.
                    return false;
                }



                // Get the expiration date entered by the customer.
                string expirationDate = guna2TextBox11.Text.Trim();

                // Check whether the date follows the MM/YY format.
                bool hasValidFormat =
                    System.Text.RegularExpressions.Regex.IsMatch(
                        expirationDate,
                        @"^(0[1-9]|1[0-2])/\d{2}$");

                // Reject the date if its format or month is invalid.
                if (!hasValidFormat)
                {
                    MessageBox.Show(
                        "Please enter a valid expiration date in MM/YY format.",
                        "Invalid Expiration Date",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    guna2TextBox11.Focus();
                    return false;
                }

                // Convert the entered month into an integer.
                int expirationMonth = int.Parse(expirationDate.Substring(0, 2));

                // Convert the two-digit year into a four-digit year.
                int expirationYear = 2000 + int.Parse(expirationDate.Substring(3, 2));

                // Get the current month and year.
                DateTime currentDate = DateTime.Now;

                // Create a date representing the last day of the expiration month.
                DateTime cardExpiry = new DateTime(
                    expirationYear,
                    expirationMonth,
                    DateTime.DaysInMonth(expirationYear, expirationMonth));

                // Reject the date if the card has already expired.
                if (cardExpiry < new DateTime(currentDate.Year, currentDate.Month, 1))
                {
                    MessageBox.Show(
                        "Your card has expired. Please enter another expiration date.",
                        "Expired Card",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    guna2TextBox11.Focus();
                    return false;
                }



                // Get the CVV entered by the customer.
                string cvv = guna2TextBox12.Text.Trim();

                // Check whether the CVV contains exactly 3 or 4 digits.
                bool isValidCVV =
                    System.Text.RegularExpressions.Regex.IsMatch(
                        cvv,
                        @"^\d{3,4}$");

                // Reject the CVV if it doesn't match the required format.
                if (!isValidCVV)
                {
                    // Display a warning when the CVV is invalid.
                    MessageBox.Show(
                        "Please enter a valid 3 or 4-digit CVV.",
                        "Invalid CVV",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    // Return focus to the CVV textbox.
                    guna2TextBox12.Focus();

                    // Stop validation.
                    return false;
                }



                // Get the name entered on the card.
                string nameOnCard = guna2TextBox13.Text.Trim();

                // Check whether the Name on Card field is empty.
                if (string.IsNullOrWhiteSpace(nameOnCard))
                {
                    // Display a warning if the cardholder name is missing.
                    MessageBox.Show(
                        "Please enter the Name on Card.",
                        "Missing Information",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    // Return focus to the Name on Card textbox.
                    guna2TextBox13.Focus();

                    // Stop validation because the name is missing.
                    return false;
                }

            }


            // Check if Address is empty.
            if (string.IsNullOrWhiteSpace(guna2TextBox6.Text))
            {
                MessageBox.Show("Please enter your Address.",
                    "Missing Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                guna2TextBox6.Focus();
                return false;
            }

            // Check if City is empty.
            if (string.IsNullOrWhiteSpace(guna2TextBox9.Text))
            {
                MessageBox.Show("Please enter your City.",
                    "Missing Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                guna2TextBox9.Focus();
                return false;
            }

            // Check if ZIP/Postal Code is empty.
            if (string.IsNullOrWhiteSpace(guna2TextBox7.Text))
            {
                MessageBox.Show("Please enter your ZIP/Postal Code.",
                    "Missing Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                guna2TextBox7.Focus();
                return false;
            }

            // Check if Province/Region is empty.
            if (string.IsNullOrWhiteSpace(guna2TextBox3.Text))
            {
                MessageBox.Show("Please enter your Province/Region.",
                    "Missing Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                guna2TextBox3.Focus();
                return false;
            }


            // Check whether the customer selected a country.
            if (guna2ComboBox3.SelectedIndex == -1)
            {
                // Display a warning if no country was selected.
                MessageBox.Show(
                    "Please select your Country.",
                    "Missing Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                // Focus the Country dropdown.
                guna2ComboBox3.Focus();

                // Stop validation because the country is missing.
                return false;
            }


            // Check if the customer accepted the Privacy Terms.
            if (!guna2CheckBox1.Checked)
            {
                MessageBox.Show("Please agree to the Privacy Terms.",
                    "Agreement Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                guna2CheckBox1.Focus();
                return false;
            }

            // Check if the customer accepted the Booking Conditions.
            if (!guna2CheckBox2.Checked)
            {
                MessageBox.Show("Please agree to the Booking Conditions.",
                    "Agreement Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                guna2CheckBox2.Focus();
                return false;
            }

            // Check if the customer accepted the Hotel Policies.
            if (!guna2CheckBox3.Checked)
            {
                MessageBox.Show("Please agree to the Hotel Policies.",
                    "Agreement Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                guna2CheckBox3.Focus();
                return false;
            }


            // Check whether the customer selected Deposit or Full Payment.
            if (string.IsNullOrWhiteSpace(selectedPaymentOption))
            {
                MessageBox.Show(
                    "Please select either 30% Deposit or Full Payment.",
                    "Payment Option Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                // Stop validation until a payment option is selected.
                return false;
            }


            // Check whether the customer selected a payment method.
            if (string.IsNullOrWhiteSpace(selectedPaymentMethod))
            {
                // Display a warning if no payment method was selected.
                MessageBox.Show(
                    "Please select a payment method.",
                    "Payment Method Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                // Stop validation because no payment method was selected.
                return false;
            }


            // Return true if all required fields and agreements are valid.
            return true;
        }





        // Saves the customer, reservations, and simulated payment records to SQL Server.
        private bool SaveBookingToDatabase() // also long ass methodes just so vae the info and database
        {
            // Make sure the customer has a valid authenticated account.
            // CustomerID must be greater than 0 before saving a reservation.
            if (!IsCustomerAuthenticated || AuthenticatedCustomerID <= 0) // basically as long as the value is not 1 eror
            {
                // Display an error if the customer session is missing or invalid.
                MessageBox.Show(
                    "Customer authentication is required before saving a booking.",
                    "Authentication Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                // Stop the booking process to prevent an invalid customer record.
                return false;
            }

            // Make sure there are selected rooms.
            if (selectedRoomsForBooking == null || selectedRoomsForBooking.Count == 0)
            {
                MessageBox.Show("No rooms have been selected.",
                    "Booking Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return false;
            }

            // Make sure the guest count and booking dates are valid.
            if (totalGuests <= 0 || bookingCheckOutDate <= bookingCheckInDate)
            {
                MessageBox.Show("The booking dates or guest count are invalid.",
                    "Booking Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return false;
            }

            // Determine the amount selected by the customer.
            decimal amountToPay =
                selectedPaymentOption == "Deposit"
                ? depositAmount
                : checkoutTotal;

            // Calculate the combined nightly price of all selected rooms.
            decimal totalRoomRate = selectedRoomsForBooking.Sum(room => room.PricePerNight);

            // Make sure the payment amount and room prices are valid.
            if (amountToPay <= 0 || totalRoomRate <= 0)
            {
                MessageBox.Show("The payment amount or room price is invalid.",
                    "Booking Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return false;
            }

            // Combine the customer's address fields into the database Address column.
            string fullAddress = string.Join(", ",
                new string[]
                {
                    guna2TextBox6.Text.Trim(),
                    guna2TextBox9.Text.Trim(),
                    guna2TextBox3.Text.Trim(),
                    guna2TextBox7.Text.Trim(),
                    guna2ComboBox3.Text.Trim()
                });

            // Make sure the combined address fits the database column.
            if (fullAddress.Length > 255)
            {
                MessageBox.Show("Your complete address is too long.",
                    "Invalid Address",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return false;
            }

            try
            { // starting from here is mfk JARVIS thing database is hard FR
                using (SqlConnection connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Start a transaction so all booking records are saved together.
                    using (SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                    {
                        try
                        {
                            // STEP 1: Update the existing authenticated customer.
                            // We use the CustomerID from the login session instead of
                            // inserting a new customer record for every reservation.

                            int customerID = AuthenticatedCustomerID;

                            // SQL UPDATE statement for the existing customer record.
                            string customerQuery = @"
                                UPDATE dbo.CUSTOMER
                                SET
                                    FirstName = @FirstName,
                                    LastName = @LastName,
                                    ContactNumber = @ContactNumber,
                                    Email = @Email,
                                    Address = @Address
                                WHERE CustomerID = @CustomerID;";

                            // Execute the UPDATE statement inside the current transaction.
                            using (SqlCommand command =
                                new SqlCommand(customerQuery, connection, transaction))
                            {
                                // Supply the customer's updated first name.
                                command.Parameters.Add("@FirstName", SqlDbType.VarChar, 50)
                                    .Value = guna2TextBox1.Text.Trim();

                                // Supply the customer's updated last name.
                                command.Parameters.Add("@LastName", SqlDbType.VarChar, 50)
                                    .Value = guna2TextBox2.Text.Trim();

                                // Supply the customer's contact number.
                                command.Parameters.Add("@ContactNumber", SqlDbType.VarChar, 20)
                                    .Value = guna2TextBox5.Text.Trim();

                                // Supply the customer's email address.
                                command.Parameters.Add("@Email", SqlDbType.VarChar, 100)
                                    .Value = guna2TextBox4.Text.Trim();

                                // Supply the customer's complete address.
                                command.Parameters.Add("@Address", SqlDbType.VarChar, 255)
                                    .Value = fullAddress;

                                // Identify which existing customer record must be updated.
                                command.Parameters.Add("@CustomerID", SqlDbType.Int)
                                    .Value = customerID;

                                // Execute the UPDATE and get the number of affected rows.
                                int rowsAffected = command.ExecuteNonQuery();

                                // Stop the transaction if the customer record cannot be found.
                                if (rowsAffected != 1)
                                {
                                    throw new Exception("The authenticated customer record could not be found.");
                                }
                            }

                            // STEP 2: Prepare the reservation and payment queries.
                            string availabilityQuery = @"
                                SELECT COUNT(1)
                                FROM dbo.ROOM AS R WITH (UPDLOCK, HOLDLOCK)
                                WHERE R.RoomID = @RoomID
                                    AND R.Status = 'Available'

                                    AND NOT EXISTS
                                (
                                SELECT 1
                                FROM dbo.RESERVATION AS RES
                                WHERE RES.RoomID = R.RoomID
                                    AND RES.Status IN ('Pending', 'Confirmed')
                                    AND RES.CheckInDate < @CheckOutDate
                                    AND RES.CheckOutDate > @CheckInDate
                                )

                                AND NOT EXISTS
                                (
                                SELECT 1
                                FROM dbo.TEMP_RESERVATION_HOLD AS H
                                WHERE H.RoomID = R.RoomID
                                    AND H.CheckInDate < @CheckOutDate
                                    AND H.CheckOutDate > @CheckInDate
                                );";

                            string reservationQuery = @"
                                INSERT INTO dbo.RESERVATION
                                (
                                    CustomerID,
                                    RoomID,
                                    ReservationDate,
                                    CheckInDate,
                                    CheckOutDate,
                                    NumberOfGuests,
                                    Status
                                )
                                VALUES
                                (
                                    @CustomerID,
                                    @RoomID,
                                    @ReservationDate,
                                    @CheckInDate,
                                    @CheckOutDate,
                                    @NumberOfGuests,
                                    @Status
                                );

                                SELECT CAST(SCOPE_IDENTITY() AS INT);";

                            string paymentQuery = @"
                                INSERT INTO dbo.PAYMENT
                                (
                                    ReservationID,
                                    PaymentDate,
                                    Amount,
                                    PaymentMethod,
                                    PaymentStatus,
                                    PaymentType
                                )
                                VALUES
                                (
                                    @ReservationID,
                                    @PaymentDate,
                                    @Amount,
                                    @PaymentMethod,
                                    @PaymentStatus,
                                    @PaymentType
                                );";

                            // Stores the first generated ReservationID.
                            // This will be used as the confirmation reference.
                            int firstReservationID = 0;

                            // Stores all ReservationIDs created for this booking.
                            List<int> bookingReservationIDs = new List<int>();

                            // Keep track of the remaining amount to allocate.
                            decimal remainingAmount = amountToPay;

                            // STEP 3: Create one reservation and payment per selected room.
                            for (int i = 0; i < selectedRoomsForBooking.Count; i++)
                            {
                                SelectedRoomInfo room = selectedRoomsForBooking[i];

                                // Check whether this room is still available.
                                using (SqlCommand command =
                                    new SqlCommand(availabilityQuery, connection, transaction))
                                {
                                    command.Parameters.Add("@RoomID", SqlDbType.Int)
                                        .Value = room.RoomID;

                                    command.Parameters.Add("@CheckInDate", SqlDbType.Date)
                                        .Value = bookingCheckInDate.Date;

                                    command.Parameters.Add("@CheckOutDate", SqlDbType.Date)
                                        .Value = bookingCheckOutDate.Date;

                                    int available = Convert.ToInt32(command.ExecuteScalar());

                                    if (available == 0)
                                    {
                                        throw new Exception(
                                            "Room " + room.RoomNumber +
                                            " is no longer available for your selected dates.");
                                    }
                                }

                                // Allocate the payment amount proportionally to this room.
                                decimal roomPayment;

                                if (i == selectedRoomsForBooking.Count - 1)
                                {
                                    // Give the last room the remaining amount.
                                    // This prevents rounding differences.
                                    roomPayment = remainingAmount;
                                }
                                else
                                {
                                    roomPayment = Math.Round(
                                        amountToPay * (room.PricePerNight / totalRoomRate),
                                        2,
                                        MidpointRounding.AwayFromZero);
                                }

                                remainingAmount -= roomPayment;

                                // Insert the reservation for this physical room.
                                int reservationID;

                                using (SqlCommand command =
                                    new SqlCommand(reservationQuery, connection, transaction))
                                {
                                    command.Parameters.Add("@CustomerID", SqlDbType.Int)
                                        .Value = customerID;

                                    command.Parameters.Add("@RoomID", SqlDbType.Int)
                                        .Value = room.RoomID;

                                    command.Parameters.Add("@ReservationDate", SqlDbType.DateTime)
                                        .Value = DateTime.Now;

                                    command.Parameters.Add("@CheckInDate", SqlDbType.Date)
                                        .Value = bookingCheckInDate.Date;

                                    command.Parameters.Add("@CheckOutDate", SqlDbType.Date)
                                        .Value = bookingCheckOutDate.Date;

                                    command.Parameters.Add("@NumberOfGuests", SqlDbType.Int)
                                        .Value = totalGuests;

                                    command.Parameters.Add("@Status", SqlDbType.VarChar, 20)
                                        .Value = "Pending";

                                    // Retrieve the generated ReservationID.
                                    reservationID = Convert.ToInt32(command.ExecuteScalar());
                                    // Save the first ReservationID as the booking confirmation reference.
                                    // Multiple selected rooms each have their own ReservationID.
                                    if (firstReservationID == 0)
                                    {
                                        firstReservationID = reservationID;
                                    }

                                    // Add this reservation ID to the current booking's list.
                                    bookingReservationIDs.Add(reservationID);
                                }

                                // Insert the simulated payment record for this reservation.
                                using (SqlCommand command =
                                    new SqlCommand(paymentQuery, connection, transaction))
                                {
                                    command.Parameters.Add("@ReservationID", SqlDbType.Int)
                                        .Value = reservationID;

                                    command.Parameters.Add("@PaymentDate", SqlDbType.DateTime)
                                        .Value = DateTime.Now;

                                    command.Parameters.Add("@Amount", SqlDbType.Decimal)
                                        .Value = roomPayment;

                                    command.Parameters["@Amount"].Precision = 10;
                                    command.Parameters["@Amount"].Scale = 2;

                                    command.Parameters.Add("@PaymentMethod", SqlDbType.VarChar, 30)
                                        .Value = selectedPaymentMethod;

                                    command.Parameters.Add("@PaymentStatus", SqlDbType.VarChar, 20)
                                        .Value = "Pending";

                                    command.Parameters.Add("@PaymentType", SqlDbType.VarChar, 30)
                                        .Value = selectedPaymentOption;

                                    command.ExecuteNonQuery();
                                }


                                // Mark the reservation as confirmed
                                // after the simulated payment succeeds.
                                string confirmReservationQuery = @"
                                    UPDATE dbo.RESERVATION
                                    SET Status = @Status
                                    WHERE ReservationID = @ReservationID;";

                                using (SqlCommand command =
                                    new SqlCommand(confirmReservationQuery, connection, transaction))
                                {
                                    command.Parameters.Add("@Status", SqlDbType.VarChar, 20)
                                        .Value = "Confirmed";

                                    command.Parameters.Add("@ReservationID", SqlDbType.Int)
                                        .Value = reservationID;

                                    command.ExecuteNonQuery();
                                }

                                // Mark the payment as paid.
                                string confirmPaymentQuery = @"
                                    UPDATE dbo.PAYMENT
                                    SET PaymentStatus = @PaymentStatus
                                    WHERE ReservationID = @ReservationID;";

                                using (SqlCommand command =
                                    new SqlCommand(confirmPaymentQuery, connection, transaction))
                                {
                                    command.Parameters.Add("@PaymentStatus", SqlDbType.VarChar, 20)
                                        .Value = "Paid";

                                    command.Parameters.Add("@ReservationID", SqlDbType.Int)
                                        .Value = reservationID;

                                    command.ExecuteNonQuery();
                                }


                            }

                            // Generate one confirmation code using the first ReservationID.
                            // All rooms in this booking will share this confirmation code.
                            string bookingConfirmationCode =
                                "GS-" + firstReservationID.ToString("D6");

                            // Update every reservation created for this booking.
                            foreach (int reservationID in bookingReservationIDs)
                            {
                                string confirmationCodeQuery = @"
                                    UPDATE dbo.RESERVATION
                                    SET ConfirmationCode = @ConfirmationCode
                                    WHERE ReservationID = @ReservationID;";

                                using (SqlCommand command = new SqlCommand(
                                    confirmationCodeQuery, connection, transaction))
                                {
                                    // Assign the shared confirmation code.
                                    command.Parameters.Add("@ConfirmationCode", SqlDbType.VarChar, 20)
                                        .Value = bookingConfirmationCode;

                                    // Identify the reservation record to update.
                                    command.Parameters.Add("@ReservationID", SqlDbType.Int)
                                        .Value = reservationID;

                                    // Save the confirmation code inside the current transaction.
                                    command.ExecuteNonQuery();
                                }
                            }

                            // Save all inserted records permanently.
                            transaction.Commit();

                            // Prepare confirmation information only after a successful commit.

                            // Store the same confirmation code that was saved in the database.
                            ConfirmationCode = bookingConfirmationCode;

                            // Combine the customer's first and last names.
                            CustomerFullName =
                                guna2TextBox1.Text.Trim() + " " +
                                guna2TextBox2.Text.Trim();

                            // Store the customer's email address.
                            CustomerEmail = guna2TextBox4.Text.Trim();

                            // Store the customer's check-in and check-out dates.
                            StayDates =
                                $"{bookingCheckInDate:MMM dd, yyyy} - " +
                                $"{bookingCheckOutDate:MMM dd, yyyy}";


                            // Combine all selected room names and physical room numbers.
                            // Use HTML line breaks so Guna2HtmlLabel displays
                            // each selected room on a separate line.
                            RoomSummary = string.Join(
                                "<br/>",
                                selectedRoomsForBooking.Select(room =>
                                    $"{room.RoomName} - Room {room.RoomNumber}"));


                            // Store the actual amount paid (deposit or full payment).
                            AmountPaid = amountToPay;
                        }
                        catch
                        {
                            // Undo all inserts if any operation fails.
                            transaction.Rollback();

                            // Pass the original error to the outer catch block.
                            throw;
                        }
                    }
                }

                // Return true when the transaction has completed successfully.
                return true;
            }
            catch (Exception ex)
            {
                // Display the database error.
                MessageBox.Show(
                    "Unable to save the booking.\n\n" + ex.Message,
                    "Booking Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return false;
            }
        } // EDITH & JARVIS type ting





        // Runs whenever the customer presses a key in the Expiration Date textbox.
        private void guna2TextBox11_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Allow numbers, the slash character, and control keys such as Backspace.
            if (!char.IsDigit(e.KeyChar) &&
                e.KeyChar != '/' &&
                !char.IsControl(e.KeyChar)) // you dont understand? SAME
            {
                // Block letters, spaces, and other special characters.
                e.Handled = true;
            }
        }



        // Runs whenever the customer presses a key in the CVV textbox.
        private void guna2TextBox12_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Allow only digits and control keys such as Backspace.
            if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
            {
                // Block letters, spaces, and special characters.
                e.Handled = true;
            }
        }



        // Runs whenever the customer presses a key in the Card Number textbox.
        private void guna2TextBox10_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Allow digits, spaces, and control keys such as Backspace.
            if (!char.IsDigit(e.KeyChar) &&
                e.KeyChar != ' ' &&
                !char.IsControl(e.KeyChar))
            {
                // Prevent letters and other unwanted characters from appearing.
                e.Handled = true;
            }
        }



        private void guna2Button7_Click(object sender, EventArgs e) // this the yellow button confirm booking something
        {
            // Check whether the customer is logged in.
            // If not, request authentication from frmCustomerModule.
            if (!IsCustomerAuthenticated)
            {
                // Notify the main form that login is required. why because that wehere the login form 
                AuthenticationRequired?.Invoke(this, EventArgs.Empty);

                // Stop the booking process for now.
                // The customer can click Pay & Confirm again after logging in.
                return;
            }

            // Validate the customer information and checkout details.
            // Stop if any required information is missing or invalid.
            bool isValid = ValidateCustomerInformation(); // the long method

            if (!isValid)
            {
                return;
            }

            // Save the reservation and payment information to SQL Server.
            // The method returns false if saving fails.
            bool bookingSaved = SaveBookingToDatabase(); // the other long methode

            if (!bookingSaved)
            {
                return;
            }

            // Notify frmCustomerModule that the booking is confirmed.
            // The main form can now navigate to ucConfirmationPage.
            BookingConfirmed?.Invoke(this, EventArgs.Empty);  // why because that the form and this is user control
        }




        // Runs when the customer selects the 30% Deposit option.
        private void guna2Button1_Click(object sender, EventArgs e)
        {
            // Remember that the customer selected Deposit.
            selectedPaymentOption = "Deposit";

            // Highlight the Deposit button.
            guna2Button1.FillColor = Color.LightBlue;

            // Restore the Full Payment button to its unselected appearance.
            guna2Button3.FillColor = Color.WhiteSmoke;

            // Update the yellow Pay button with the deposit amount.
            UpdatePayButton();
        }

        // Runs when the customer selects Full Payment.
        private void guna2Button3_Click(object sender, EventArgs e)
        {
            // Remember that the customer selected Full Payment.
            selectedPaymentOption = "Full Payment";

            // Highlight the Full Payment button.
            guna2Button3.FillColor = Color.LightBlue;

            // Restore the Deposit button to its unselected appearance.
            guna2Button1.FillColor = Color.WhiteSmoke;

            // Update the yellow Pay button with the complete amount.
            UpdatePayButton();
        }

        // Updates the yellow Pay button based on the selected payment option.
        private void UpdatePayButton()
        {
            // Store the amount that the customer needs to pay.
            decimal amountToPay = 0m;

            // Determine which payment amount the customer selected.
            if (selectedPaymentOption == "Deposit")
            {
                amountToPay = depositAmount;
            }
            else if (selectedPaymentOption == "Full Payment")
            {
                amountToPay = checkoutTotal;
            }
            else
            {
                // No payment option has been selected yet.
                guna2Button7.Text = "Select payment option & Confirm booking";
                return;
            }

            // Display the selected payment amount on the yellow button.
            guna2Button7.Text =
                $"Pay ₱{amountToPay:N2} & Confirm booking";
        }



        // Runs when the customer selects Credit/debit card.
        private void guna2Button4_Click(object sender, EventArgs e)
        {
            // Save the selected payment method.
            selectedPaymentMethod = "Credit/Debit Card";

            // Highlight the selected payment button.
            guna2Button4.FillColor = Color.LightBlue;

            // Restore the appearance of the unselected button.
            guna2Button5.FillColor = Color.WhiteSmoke;
        }

        // Runs when the customer selects Online banking.
        private void guna2Button5_Click(object sender, EventArgs e)
        {
            // Save the selected payment method.
            selectedPaymentMethod = "Online Banking";

            // Highlight the selected payment button.
            guna2Button5.FillColor = Color.LightBlue;

            // Restore the appearance of the unselected button.
            guna2Button4.FillColor = Color.WhiteSmoke;
        }


        // Runs when the customer clicks Back to room selection (Back to room selection button)
        private void guna2Button2_Click(object sender, EventArgs e)
        {
            // Notify frmCustomerModule that the customer wants to go back.
            BackToRoomSelectionClicked?.Invoke(this, EventArgs.Empty);
        }


        // Notifies frmCustomerModule that the customer wants
        // to return to the Room Selection page.
        private void guna2Button6_Click(object sender, EventArgs e) // Runs when the customer clicks (Add another room button)
        {
            AddAnotherRoomClicked?.Invoke(this, EventArgs.Empty);
        }


        // ingnore this empty
        private void guna2TextBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void guna2TextBox2_TextChanged(object sender, EventArgs e)
        {

        }

        private void guna2PictureBox1_Click(object sender, EventArgs e)
        {

        }

        private void guna2Panel6_Paint(object sender, PaintEventArgs e)
        {

        }

        private void guna2TextBox13_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
