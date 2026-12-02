// No designer: the whole window is built in code.
//
// This is what opens when staff click the bell in the header: a simple list of the
// bookings made in the CUSTOMER module that still wait for staff, with Confirm / Decline.

using GrandSereneHotel.DatabaseAccess;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace HotelGrandSerene.StaffModule.ModalPopup
{
    public class frmCustomerBookings : Form
    {
        private static readonly Color Navy = Color.FromArgb(6, 1, 101);

        private readonly DataGridView grid = new DataGridView();
        private readonly Label lblEmpty = new Label();
        private readonly Button btnConfirm = new Button();
        private readonly Button btnDecline = new Button();
        private readonly Button btnClose = new Button();

        // True if staff confirmed or declined at least one booking (the caller then refreshes)
        public bool ChangedAnything { get; private set; }

        public frmCustomerBookings()
        {
            this.Text = "Customer Bookings";
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.ClientSize = new Size(960, 470);
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 9F);
            this.KeyPreview = true;
            this.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) this.Close(); };

            Label title = new Label();
            title.Text = "New bookings from the customer module";
            title.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            title.ForeColor = Navy;
            title.AutoSize = true;
            title.Location = new Point(20, 16);

            Label hint = new Label();
            hint.Text = "Confirm a booking to keep it, or decline it to release the rooms (the deposit is marked as refunded).";
            hint.ForeColor = SystemColors.ControlDarkDark;
            hint.AutoSize = true;
            hint.Location = new Point(22, 48);

            // ---- the list ----
            grid.Location = new Point(20, 80);
            grid.Size = new Size(920, 320);
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowHeadersVisible = false;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersHeight = 34;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Navy;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Navy;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 243, 205);
            grid.DefaultCellStyle.SelectionForeColor = Color.Black;
            grid.RowTemplate.Height = 32;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            AddColumn("Order Code", 11);
            AddColumn("Guest", 14);
            AddColumn("Phone", 11);
            AddColumn("Rooms", 16);
            AddColumn("Check-in", 10);
            AddColumn("Check-out", 10);
            AddColumn("Total", 9);
            AddColumn("Paid", 9);
            AddColumn("Booked on", 12);

            lblEmpty.Text = "No bookings are waiting.\nNew customer bookings will appear here.";
            lblEmpty.TextAlign = ContentAlignment.MiddleCenter;
            lblEmpty.ForeColor = SystemColors.ControlDarkDark;
            lblEmpty.Font = new Font("Segoe UI", 11F);
            lblEmpty.BackColor = Color.White;
            lblEmpty.Location = new Point(22, 150);
            lblEmpty.Size = new Size(916, 160);
            lblEmpty.Visible = false;

            // ---- buttons ----
            StyleButton(btnConfirm, "Confirm Booking", Color.FromArgb(22, 163, 74), Color.White);
            btnConfirm.Location = new Point(20, 415);
            btnConfirm.Size = new Size(170, 36);
            btnConfirm.Click += (s, e) => Decide(true);

            StyleButton(btnDecline, "Decline", Color.FromArgb(220, 38, 38), Color.White);
            btnDecline.Location = new Point(200, 415);
            btnDecline.Size = new Size(120, 36);
            btnDecline.Click += (s, e) => Decide(false);

            StyleButton(btnClose, "Close", Color.White, Color.Black);
            btnClose.FlatAppearance.BorderColor = Color.Silver;
            btnClose.FlatAppearance.BorderSize = 1;
            btnClose.Location = new Point(820, 415);
            btnClose.Size = new Size(120, 36);
            btnClose.Click += (s, e) => this.Close();

            this.Controls.Add(title);
            this.Controls.Add(hint);
            this.Controls.Add(grid);
            this.Controls.Add(lblEmpty);
            this.Controls.Add(btnConfirm);
            this.Controls.Add(btnDecline);
            this.Controls.Add(btnClose);
            lblEmpty.BringToFront();

            this.Shown += (s, e) => LoadData();
        }

        private void AddColumn(string header, float weight)
        {
            DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
            col.HeaderText = header;
            col.FillWeight = weight;
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
            grid.Columns.Add(col);
        }

        private static void StyleButton(Button b, string text, Color back, Color fore)
        {
            b.Text = text;
            b.BackColor = back;
            b.ForeColor = fore;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
        }

        private static string Peso(decimal amount)
        {
            return "\u20B1" + amount.ToString("N2");
        }

        private void LoadData()
        {
            grid.Rows.Clear();

            List<PendingBooking> items = new List<PendingBooking>();
            try
            {
                items = CustomerBookingService.GetPending();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not load the customer bookings.\n\n" +
                    "(Did you run 06_customer_bookings.sql in SSMS?)\n\n" + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            foreach (PendingBooking b in items)
            {
                int index = grid.Rows.Add(
                    b.Codes,
                    b.GuestName,
                    b.Phone,
                    b.Rooms,
                    b.CheckIn.ToString("MMM dd, yyyy"),
                    b.CheckOut.ToString("MMM dd, yyyy"),
                    Peso(b.Total),
                    Peso(b.Paid),
                    b.BookedOn.ToString("MMM dd, h:mm tt"));
                grid.Rows[index].Tag = b;
            }

            bool any = grid.Rows.Count > 0;
            lblEmpty.Visible = !any;
            btnConfirm.Enabled = any;
            btnDecline.Enabled = any;
            if (any) grid.Rows[0].Selected = true;
        }

        private PendingBooking SelectedBooking()
        {
            if (grid.SelectedRows.Count == 0) return null;
            return grid.SelectedRows[0].Tag as PendingBooking;
        }

        private void Decide(bool confirm)
        {
            PendingBooking b = SelectedBooking();
            if (b == null)
            {
                MessageBox.Show("Please select a booking first.", "Customer Bookings",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string stay = b.Rooms + ", " + b.CheckIn.ToString("MMM dd") + " - " + b.CheckOut.ToString("MMM dd, yyyy");
            string question = confirm
                ? "Confirm the booking of " + b.GuestName + "?\n\n" + stay
                : "Decline the booking of " + b.GuestName + "?\n\n" + stay +
                  "\n\nThe rooms will be released and the deposit of " + Peso(b.Paid) + " will be marked as refunded.";

            if (MessageBox.Show(question, confirm ? "Confirm Booking" : "Decline Booking",
                    MessageBoxButtons.YesNo, confirm ? MessageBoxIcon.Question : MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            string error = CustomerBookingService.Decide(b.CustomerId, confirm);
            if (error != null)
            {
                MessageBox.Show(error, "Customer Bookings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                LoadData();
                return;
            }

            ChangedAnything = true;
            LoadData();
        }
    }
}