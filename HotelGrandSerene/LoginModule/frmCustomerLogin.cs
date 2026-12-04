using GrandSereneHotel.DatabaseAccess; // Namespace for DatabaseHelper
using HotelGrandSerene.LoginModule;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GrandSereneHotel.LoginModule
{
    public partial class frmCustomerLogin : Form
    {
        // Stores the ID of the authenticated customer.
        public int AuthenticatedCustomerID { get; private set; }

        // Stores the username of the authenticated customer.
        public string AuthenticatedUsername { get; private set; }

        // Notifies the Customer Module when login succeeds.
        public event EventHandler LoginSuccessful;

        // Stores the CustomerID of the customer who successfully logs in.
        // This ID will be used later to retrieve the customer's reservations
        // and other account-related information.
        public int LoggedInCustomerID { get; private set; }

        public frmCustomerLogin()
        {
            InitializeComponent();

            // Make the Sign Up button look like a clickable text link.
            btnSignUp.Cursor = Cursors.Hand;

            // Remove the background when hovering.
            btnSignUp.HoverState.FillColor = Color.Transparent;

            // Remove the background when pressed.
            btnSignUp.PressedColor = Color.Transparent;

            // Mask password characters
            txtbPassword.UseSystemPasswordChar = true;

            // Set Enter key to trigger sign-in button automatically
            this.AcceptButton = btnSignin;

            // Wire KeyDown events for smooth Enter-key execution
            if (txtbUsername != null)
            {
                txtbUsername.KeyDown -= txtbUsername_KeyDown;
                txtbUsername.KeyDown += txtbUsername_KeyDown;
            }

            if (txtbPassword != null)
            {
                txtbPassword.KeyDown -= txtbPassword_KeyDown;
                txtbPassword.KeyDown += txtbPassword_KeyDown;
            }
        }

        private void btnSignin_Click(object sender, EventArgs e)
        {
            PerformLogin();
        }

        private void txtbUsername_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true; // Prevent Windows beep sound
                PerformLogin();
            }
        }

        private void txtbPassword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true; // Prevent Windows beep sound
                PerformLogin();
            }
        }

        private void PerformLogin()
        {
            // Get the username and password entered by the customer.
            string username = txtbUsername.Text.Trim();
            string password = txtbPassword.Text;

            // Check if the username field is empty.
            if (string.IsNullOrWhiteSpace(username))
            {
                MessageBox.Show(
                    "Please enter your username.",
                    "Login Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                txtbUsername.Focus();
                return;
            }

            // Check if the password field is empty.
            if (string.IsNullOrEmpty(password))
            {
                MessageBox.Show(
                    "Please enter your password.",
                    "Login Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                txtbPassword.Focus();
                return;
            }

            // Verify the customer's credentials against CUSTOMER_ACCOUNT.
            // The method returns the CustomerID if authentication succeeds.
            int customerID = ValidateCustomerCredentials(username, password);

            // A CustomerID greater than zero means the login was successful.
            if (customerID > 0)
            {
                // Store the authenticated customer's ID.
                LoggedInCustomerID = customerID;

                // Also populate the other authentication properties.
                AuthenticatedCustomerID = customerID;
                AuthenticatedUsername = username;

                MessageBox.Show(
                    "Login successful! Welcome back.",
                    "Access Granted",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                // Notify any parent form listening for successful login.
                LoginSuccessful?.Invoke(this, EventArgs.Empty);

                // Return OK so the parent form knows authentication succeeded.
                this.DialogResult = DialogResult.OK;

                // Close the login window.
                this.Close();
            }
            else
            {
                // Display an error if the credentials are incorrect
                // or the customer account is inactive.
                MessageBox.Show(
                    "Invalid username or password, or your account is inactive.",
                    "Authentication Failed",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                // Clear the password for security.
                txtbPassword.Clear();

                // Return the cursor to the password field.
                txtbPassword.Focus();

            }
        }


        // Checks whether the customer's username and password
        // match an active account in the CUSTOMER_ACCOUNT table.
        private int ValidateCustomerCredentials(string username, string password)
        {
            try
            {
                // Establish a connection to the SQL Server database.
                using (SqlConnection connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Retrieve the CustomerID and stored password hash.
                    // Only active customer accounts are allowed to log in.
                    string query = @"
                        SELECT CustomerID, PasswordHash
                        FROM dbo.CUSTOMER_ACCOUNT
                        WHERE Username = @Username
                        AND IsActive = 1";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        // Use a parameter to prevent SQL injection.
                        command.Parameters.Add(
                            "@Username",
                            SqlDbType.VarChar,
                            50).Value = username;

                        // Execute the query and read the matching account.
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            // Check whether an active account was found.
                            if (reader.Read())
                            {
                                // Retrieve the customer's ID from the database.
                                int customerID = Convert.ToInt32(reader["CustomerID"]);

                                // Retrieve the stored password hash.
                                string storedHash = reader["PasswordHash"].ToString();

                                // Verify the entered password against the stored hash.
                                // We never compare or store the customer's raw password.
                                if (PasswordHelper.VerifyPassword(password, storedHash))
                                {
                                    // Return the CustomerID if authentication succeeds.
                                    return customerID;
                                }
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                // Handle database connection or SQL execution errors.
                MessageBox.Show(
                    "Unable to access the customer database.\n\n" + ex.Message,
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            // Return zero if the account does not exist or authentication fails.
            return 0;
        }


        private void btnSignUp_Click(object sender, EventArgs e)
        {
            using (frmCustomerRegistration registrationForm = new frmCustomerRegistration())
            {
                registrationForm.ShowDialog(this);
            }


        }



        
        private void txtbUsername_TextChanged(object sender, EventArgs e) { }
        private void guna2HtmlLabel2_Click(object sender, EventArgs e) { }
        private void guna2HtmlLabel5_Click(object sender, EventArgs e) { }
        private void txtbPassword_TextChanged(object sender, EventArgs e) { }

        
    }
}
