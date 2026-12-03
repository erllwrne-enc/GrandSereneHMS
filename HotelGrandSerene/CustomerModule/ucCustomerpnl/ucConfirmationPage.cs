using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HotelGrandSerene.CustomerModule.ucCustomerpnl
{
    public partial class ucConfirmationPage : UserControl
    {
        // Notifies frmCustomerModule when the customer wants to view bookings.
        public event EventHandler ViewBookingClicked;

        // Notifies frmCustomerModule when the customer wants to return to the lobby.
        public event EventHandler LobbyClicked;

        public ucConfirmationPage()
        {
            InitializeComponent();
        }

        // Receives the booking information from frmCustomerModule
        // and displays it on the Booking Confirmation page.
        public void SetConfirmationDetails(
            string confirmationCode,
            string customerName,
            string customerEmail,
            string stayDates,
            string roomSummary,
            decimal amountPaid)
        {
            // Display the unique booking confirmation code.
            lblUniqueNum.Text = confirmationCode;

            // Display the customer's full name.
            lblName.Text = customerName;

            // Display a personalized thank-you message.
            lblThankYou.Text = $"Thank you, {customerName}!";

            // Display the email address on a separate line.
            lblGmail.Text = $"Your confirmation was sent to: {customerEmail}";

            // Display the check-in and check-out dates.
            lblDate.Text = stayDates;

            // Display all selected rooms and their physical room numbers.
            // Count the selected rooms using the HTML line breaks.
            int roomCount = Math.Max(
                1,
                roomSummary.Split(new[] { "<br/>" }, StringSplitOptions.None).Length
            );

            // Make the room heading span the confirmation page.
            lblDescrip3.Location = new Point(91, 535);

            // Move the room list below the Guest and Stay information.
            lblRoomName.Location = new Point(91, 560);

            // Allow the room list to use the available horizontal space.
            lblRoomName.Size = new Size(689, roomCount * 24);

            // Display all selected rooms.
            lblRoomName.Text = roomSummary;

            // Move the payment information below the room list.
            lblDescrip4.Top = lblRoomName.Bottom + 15;

            lblTotal.Top = lblDescrip4.Bottom + 4;

            // Move both buttons below the payment amount.
            BtnViewBooking.Top = lblTotal.Bottom + 15;
            BtnLobby.Top = lblTotal.Bottom + 15;

            // Increase the background panel height to accommodate all rooms.
            PnlBackground.Height = BtnLobby.Bottom + 17;

            // Display the actual amount paid by the customer.
            lblTotal.Text = $"₱{amountPaid:N2}";
        }

        private void BtnViewBooking_Click(object sender, EventArgs e)
        {
            // Notify frmCustomerModule to open the Reservation page.
            ViewBookingClicked?.Invoke(this, EventArgs.Empty);
        }

        private void BtnLobby_Click(object sender, EventArgs e)
        {
            // Notify frmCustomerModule to return to the customer booking page.
            LobbyClicked?.Invoke(this, EventArgs.Empty);
        }
    }
}
