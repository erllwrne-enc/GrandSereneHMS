using GrandSereneHotel.DatabaseAccess; // Provides DatabaseHelper for SQL Server connections.
using GrandSereneHotel.LoginModule;    // Provides PasswordHelper for password hashing.
using System;
using System.Data;
using System.Data.SqlClient;
using System.Net.Mail;
using System.Windows.Forms;

namespace HotelGrandSerene.LoginModule
{
    public partial class frmCustomerRegistration : Form
    {
        public frmCustomerRegistration()
        {
            InitializeComponent();

            // Hide the actual password characters for security.
            txtPassword.UseSystemPasswordChar = true;
            txtConfirmPassword.UseSystemPasswordChar = true;
        }

        // Handles the Create Account button click.
        private void btnInitialize_Click(object sender, EventArgs e) // long ass methode that does all the checking
        {
            // retrieve the information entered by the customer.
            // Trim removes unnecessary spaces around personal information.
            string email = txtEmail.Text.Trim();
            string firstName = txtFirstName.Text.Trim();
            string lastName = txtLastName.Text.Trim();
            string username = txtUsername.Text.Trim();
            string contactNumber = txtContactNumber.Text.Trim();

            // Do not trim passwords because spaces may be intentional.
            string password = txtPassword.Text;
            string confirmPassword = txtConfirmPassword.Text;

            //Validate required fields.
            // Registration cannot continue if an important field is empty.
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrEmpty(password) ||
                string.IsNullOrEmpty(confirmPassword))
            {
                MessageBox.Show(
                    "Please fill out all required fields.",
                    "Validation Warning",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            // Validate the email address format.
            // MailAddress checks whether the supplied address is valid.
            try
            {
                MailAddress emailAddress = new MailAddress(email);

                if (!emailAddress.Address.Equals(email, StringComparison.OrdinalIgnoreCase))
                {
                    throw new FormatException();
                }
            }
            catch (FormatException)
            {
                MessageBox.Show(
                    "Please enter a valid email address.",
                    "Invalid Email",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                txtEmail.Focus();
                return;
            }

            // Check the maximum lengths of database columns.
            // This prevents values from exceeding the SQL Server column sizes.
            if (email.Length > 100 ||
                firstName.Length > 50 ||
                lastName.Length > 50 ||
                username.Length > 50 ||
                contactNumber.Length > 20)
            {
                MessageBox.Show(
                    "One or more fields exceed the allowed character limit.",
                    "Validation Warning",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            // Make sure both password fields contain the same password.
            if (password != confirmPassword)
            {
                MessageBox.Show(
                    "Passwords do not match. Please try again.",
                    "Password Mismatch",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                txtConfirmPassword.Clear();
                txtConfirmPassword.Focus();
                return;
            }

            // Require a minimum password length.
            if (password.Length < 8)
            {
                MessageBox.Show(
                    "Your password must contain at least 8 characters.",
                    "Weak Password",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                txtPassword.Focus();
                return;
            }

            try
            {
                // Hash the customer's password.
                // PasswordHelper uses PBKDF2 with SHA-256 and a random salt.
                // Only the resulting hash will be saved in the database.
                string passwordHash = PasswordHelper.HashPassword(password);

                
                using (SqlConnection connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Both CUSTOMER and CUSTOMER_ACCOUNT must be saved together
                    using (SqlTransaction transaction = connection.BeginTransaction())
                    {
                        try
                        {
                            // SCheck whether the username or email is already registered.
                            string checkQuery = @"
                                SELECT
                                    (SELECT COUNT(*)
                                     FROM dbo.CUSTOMER_ACCOUNT
                                     WHERE Username = @Username) AS UsernameCount,

                                    (SELECT COUNT(*)
                                     FROM dbo.CUSTOMER
                                     WHERE Email = @Email) AS EmailCount;
                            ";

                            int usernameCount;
                            int emailCount;

                            using (SqlCommand checkCommand = new SqlCommand(checkQuery,connection,transaction))
                            {
                                // Pass the username as a SQL parameter.
                                checkCommand.Parameters.Add(
                                    "@Username",
                                    SqlDbType.VarChar,
                                    50).Value = username;

                                // Pass the email as a SQL parameter.
                                checkCommand.Parameters.Add(
                                    "@Email",
                                    SqlDbType.VarChar,
                                    100).Value = email;

                                // Execute the duplicate-checking query.
                                using (SqlDataReader reader = checkCommand.ExecuteReader())
                                {
                                    reader.Read();

                                    usernameCount = Convert.ToInt32(reader["UsernameCount"]);

                                    emailCount = Convert.ToInt32(reader["EmailCount"]);
                                }
                            }

                            // Stop registration if the username already exists.
                            if (usernameCount > 0)
                            {
                                transaction.Rollback();

                                MessageBox.Show(
                                    "This username is already taken.",
                                    "Duplicate Username",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Warning);

                                txtUsername.Focus();
                                return;
                            }

                            // Stop registration if the email already exists.
                            if (emailCount > 0)
                            {
                                transaction.Rollback();

                                MessageBox.Show(
                                    "This email address is already registered.",
                                    "Duplicate Email",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Warning);

                                txtEmail.Focus();
                                return;
                            }

                            // Insert the customer's personal information.
                            // CustomerID is automatically generated by SQL Server.
                            string customerQuery = @"
                                INSERT INTO dbo.CUSTOMER
                                (
                                    FirstName,
                                    LastName,
                                    ContactNumber,
                                    Email
                                )
                                OUTPUT INSERTED.CustomerID
                                VALUES
                                (
                                    @FirstName,
                                    @LastName,
                                    @ContactNumber,
                                    @Email
                                );
                            ";

                            int customerID;

                            using (SqlCommand customerCommand =
                                new SqlCommand(
                                    customerQuery,
                                    connection,
                                    transaction))
                            {
                                customerCommand.Parameters.Add(
                                    "@FirstName",
                                    SqlDbType.VarChar,
                                    50).Value = firstName;

                                customerCommand.Parameters.Add(
                                    "@LastName",
                                    SqlDbType.VarChar,
                                    50).Value = lastName;

                                // Contact number is optional.
                                // Save SQL NULL if the customer leaves it empty.
                                customerCommand.Parameters.Add(
                                    "@ContactNumber",
                                    SqlDbType.VarChar,
                                    20).Value =
                                    string.IsNullOrWhiteSpace(contactNumber)
                                    ? (object)DBNull.Value
                                    : contactNumber;

                                customerCommand.Parameters.Add(
                                    "@Email",
                                    SqlDbType.VarChar,
                                    100).Value = email;

                                // ExecuteScalar retrieves the generated CustomerID.
                                customerID = Convert.ToInt32(customerCommand.ExecuteScalar());
                            }

                            // Insert the customer's login credentials.
                            // CustomerID connects this account to the CUSTOMER record.
                            string accountQuery = @"
                                INSERT INTO dbo.CUSTOMER_ACCOUNT
                                (
                                    CustomerID,
                                    Username,
                                    PasswordHash,
                                    CreatedAt,
                                    IsActive
                                )
                                VALUES
                                (
                                    @CustomerID,
                                    @Username,
                                    @PasswordHash,
                                    GETDATE(),
                                    1
                                );
                            ";

                            using (SqlCommand accountCommand =
                                new SqlCommand(
                                    accountQuery,
                                    connection,
                                    transaction))
                            {
                                // Link the account to the newly created customer.
                                accountCommand.Parameters.Add(
                                    "@CustomerID",
                                    SqlDbType.Int).Value = customerID;

                                accountCommand.Parameters.Add(
                                    "@Username",
                                    SqlDbType.VarChar,
                                    50).Value = username;

                                // Save the password hash, never the original password.
                                accountCommand.Parameters.Add(
                                    "@PasswordHash",
                                    SqlDbType.VarChar,
                                    255).Value = passwordHash;

                                // Execute the account insertion.
                                accountCommand.ExecuteNonQuery();
                            }

                            
                            // Both database records are now permanently saved.
                            transaction.Commit();
                        }
                        catch
                        {
                            // If any database operation fails,
                            // undo both insertions.
                            transaction.Rollback();

                            // Pass the error to the outer exception handler.
                            throw;
                        }
                    }
                }

                //Notify the customer that registration succeeded.
                MessageBox.Show(
                    "Your Grand Serene account has been created successfully!\n\n" +
                    "Username: " + username +
                    "\n\nYou can now log in to your account.",
                    "Registration Successful",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                // Notify the form that opened registration
                // that account creation was successful.
                this.DialogResult = DialogResult.OK;

                
                this.Close();
            }
            catch (SqlException ex)
            {
                
                MessageBox.Show(
                    "Unable to save your registration.\n\n" + ex.Message,
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                // Handle other unexpected registration errors.
                MessageBox.Show(
                    "Registration failed.\n\n" + ex.Message,
                    "Registration Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }


        private void frmAdministratorInitialize_Load(object sender, EventArgs e) { }
        private void guna2HtmlLabel5_Click(object sender, EventArgs e) { }
        private void TxtbIdNumber_TextChanged(object sender, EventArgs e) { }
        private void txtbFullName_TextChanged(object sender, EventArgs e) { }
        private void txtbCreatePassword_TextChanged(object sender, EventArgs e) { }
        private void txtbConfirmPassword_TextChanged(object sender, EventArgs e) { }
        private void guna2HtmlLabel4_Click(object sender, EventArgs e) { }
        private void guna2TextBox1_TextChanged(object sender, EventArgs e) { }
        private void txtbFirstName_TextChanged(object sender, EventArgs e) { }
        private void txtbLastName_TextChanged(object sender, EventArgs e) { }
        private void txtbContactNumber_TextChanged(object sender, EventArgs e) { }
    }
}
