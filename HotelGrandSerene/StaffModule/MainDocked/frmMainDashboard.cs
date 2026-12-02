using HotelGrandSerene.CustomerModule.ucCustomerpnl;
using HotelGrandSerene.DashboardModule.UserControlNavigation;
using HotelGrandSerene.StaffModule.ModalPopup;
using HotelGrandSerene.StaffModule.UserControlNavigation;
using GrandSereneHotel.LoginModule;
using GrandSereneHotel.DatabaseAccess;
using System.Drawing.Drawing2D;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace GrandSereneHotel.DashboardModule.MainDocked
{
    public partial class frmMainDashboard : Form
    {
        // Real-time clock timer field
        private Timer clockTimer;
        private Label lblNotifBadge;      // the little red number on the bell
        private Timer notifTimer;         // checks for new customer bookings
        private int lastPendingCount = 0;

        // Tracks whether the user intentionally signed out to prevent Application.Exit() on close
        private bool isLoggingOut = false;

        public frmMainDashboard()
        {
            InitializeComponent();
        }

        private void frmMainDashboard_Load(object sender, EventArgs e)
        {
            // 1. Initial date and 24-hour clock display
            UpdateDateTime();

            // 2. Initialize real-time clock timer (Ticks every 1 second)
            clockTimer = new Timer();
            clockTimer.Interval = 1000;
            clockTimer.Tick += ClockTimer_Tick;
            clockTimer.Start();

            // 3. Trigger default startup view
            Guna.UI2.WinForms.Guna2Button firstTab = ApplyRoleAccess();
            if (firstTab != null) firstTab.PerformClick();     // e.g. Housekeeping opens on Rooms
            SetupNotifications();
        }

        private Guna.UI2.WinForms.Guna2Button ApplyRoleAccess()
        {
            Guna.UI2.WinForms.Guna2Button[] tabs =
                { btnDashboard, btnReservation, btnRooms, btnGuests, btnFinance, btnStaff, btnSuperAdmin };
            bool[] allowed =
            {
                CurrentUser.CanViewDashboard,
                CurrentUser.CanViewReservations,
                CurrentUser.CanViewRooms,
                CurrentUser.CanViewGuests,
                CurrentUser.CanViewFinance,
                CurrentUser.CanViewStaff,
                CurrentUser.CanManageAccounts
            };

            int y = btnDashboard.Top;                 // the sidebar starts where Dashboard starts
            Guna.UI2.WinForms.Guna2Button first = null;

            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].Visible = allowed[i];
                if (!allowed[i]) continue;

                tabs[i].Top = y;                      // pack the visible buttons together
                y += tabs[i].Height + 16;
                if (first == null) first = tabs[i];
            }

            btnNewReservation.Visible = CurrentUser.CanCreateReservation;
            return first;
        }

        private void ClockTimer_Tick(object sender, EventArgs e)
        {
            UpdateDateTime();
        }

        private void UpdateDateTime()
        {
            // Format: Thursday, August 14, 2026  |  14:05:09
            lblCurrentDate.Text = DateTime.Now.ToString("dddd, MMMM d, yyyy  |  HH:mm:ss");
        }

        // Reusable helper method to clear pnlDashmain and load new UserControls
        private void LoadView(UserControl uc)
        {
            pnlDashmain.Controls.Clear();
            uc.Dock = DockStyle.Fill;
            pnlDashmain.Controls.Add(uc);
            uc.BringToFront();

            btnNewReservation.Visible = CurrentUser.CanCreateReservation && !(uc is ucReservation);
        }

        #region --- Navigation Handlers ---

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            LoadView(new ucDashboard());
        }

        private void btnGuests_Click_1(object sender, EventArgs e)
        {
            LoadView(new ucGuest());
        }

        private void btnStaff_Click_1(object sender, EventArgs e)
        {
            ucStaff staffView = new ucStaff();
            staffView.LoadStaffData(); // Explicitly force SQL data fetch before loading view
            LoadView(staffView);
        }


        private void btnFinance_Click_1(object sender, EventArgs e)
        {
            LoadView(new ucFinance());
        }

        private void btnRooms_Click_1(object sender, EventArgs e)
        {
            ucRooms roomsControl = new ucRooms();
            roomsControl.LoadRoomData(); // Explicitly trigger query before loading view
            LoadView(roomsControl);
        }

        private void btnReservation_Click(object sender, EventArgs e)
        {
            LoadView(new ucReservation());
        }

        //      The booking steps move into a public method so the Reservations panel
        //      button can start the very same flow.
        private void btnNewReservation_Click(object sender, EventArgs e)
        {
            StartNewReservation();
        }

        public void StartNewReservation()
        {
            // Create dim overlay form
            Form overlay = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                BackColor = Color.Black,
                Opacity = 0.50,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual
            };

            overlay.Size = this.Size;
            overlay.Location = this.Location;
            overlay.Show(this);

            bool booked = false;
            try
            {
                // Step 1: pick rooms
                using (frmRoomSelection roomModal = new frmRoomSelection())
                {
                    roomModal.StartPosition = FormStartPosition.CenterParent;

                    if (roomModal.ShowDialog(overlay) == DialogResult.OK)
                    {
                        // Step 2: guest details + payment
                        using (frmNewReservation resModal = new frmNewReservation(roomModal.HoldIDs))
                        {
                            resModal.StartPosition = FormStartPosition.CenterParent;
                            booked = resModal.ShowDialog(overlay) == DialogResult.OK;
                        }
                    }
                }
            }
            finally
            {
                overlay.Dispose();
            }

            // Show the new booking right away
            if (booked) LoadView(new ucReservation());
        }


        // endregion

        // --- Sign Out & Form Lifecycle Handlers ---


        private void PerformSignOut()
        {
            // Ask for confirmation before logging out
            DialogResult result = MessageBox.Show(
                "Are you sure you want to sign out?",
                "Confirm Sign Out",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                // Set sign-out flag so FormClosed doesn't kill the whole app
                isLoggingOut = true;

                // Stop clock timer if active
                if (clockTimer != null)
                {
                    clockTimer.Stop();
                    clockTimer.Dispose();
                }
                if (notifTimer != null)
                {
                    notifTimer.Stop();
                    notifTimer.Dispose();
                }

                // Open new login form instance
                GrandSereneHotel.LoginModule.frmLogin loginForm = new GrandSereneHotel.LoginModule.frmLogin();
                loginForm.Show();

                // Close current dashboard form
                this.Close();
            }
        }

        private void frmMainDashboard_FormClosed(object sender, FormClosedEventArgs e)
        {
            // If the user closed the window directly (without clicking Sign Out), exit app completely
            if (!isLoggingOut)
            {
                Application.Exit();
            }
        }

        //endregion

        // Unused Navigation Stubs & Designer Placeholders ---

        private void btnReservations_Click(object sender, EventArgs e) { }
        private void btnRooms_Click(object sender, EventArgs e) { }
        private void btnGuests_Click(object sender, EventArgs e) { }
        private void btnFinance_Click(object sender, EventArgs e) { }
        private void btnStaff_Click(object sender, EventArgs e) { }

        private void pnlDashmain_Paint(object sender, PaintEventArgs e) { }
        private void guna2HtmlLabel2_Click(object sender, EventArgs e) { }
        private void guna2HtmlLabel3_Click(object sender, EventArgs e) { }
        private void ucDashboardHome_Load(object sender, EventArgs e) { }
        private void lblCurrentDate_Click(object sender, EventArgs e) { }
        private void pnlLeftpanel_Paint(object sender, PaintEventArgs e) { }
        private void PicNotif_Click(object sender, EventArgs e)
        {
            ShowCustomerBookings();
        }

        private void SetupNotifications()
        {
            // Housekeeping has no Reservations tab, so no bell either
            PicNotif.Visible = CurrentUser.CanViewReservations;
            if (!CurrentUser.CanViewReservations) return;

            PicNotif.Cursor = Cursors.Hand;

            lblNotifBadge = new Label();
            lblNotifBadge.AutoSize = false;
            lblNotifBadge.Size = new Size(20, 20);
            lblNotifBadge.BackColor = Color.FromArgb(220, 38, 38);
            lblNotifBadge.ForeColor = Color.White;
            lblNotifBadge.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
            lblNotifBadge.TextAlign = ContentAlignment.MiddleCenter;
            lblNotifBadge.Cursor = Cursors.Hand;
            lblNotifBadge.Location = new Point(PicNotif.Right - 12, PicNotif.Top - 8);
            lblNotifBadge.Visible = false;
            using (GraphicsPath circle = new GraphicsPath())
            {
                circle.AddEllipse(0, 0, 20, 20);
                lblNotifBadge.Region = new Region(circle);   // makes the label round
            }
            lblNotifBadge.Click += (s, e) => ShowCustomerBookings();
            PicNotif.Parent.Controls.Add(lblNotifBadge);
            lblNotifBadge.BringToFront();

            notifTimer = new Timer();
            notifTimer.Interval = 15000;                     // every 15 seconds
            notifTimer.Tick += (s, e) => RefreshNotificationBadge(true);
            notifTimer.Start();

            RefreshNotificationBadge(false);
        }

        private void RefreshNotificationBadge(bool playSoundOnNew)
        {
            if (lblNotifBadge == null) return;
            try
            {
                int count = CustomerBookingService.CountPending();
                lblNotifBadge.Text = count > 9 ? "9+" : count.ToString();
                lblNotifBadge.Visible = count > 0;

                if (playSoundOnNew && count > lastPendingCount)
                    System.Media.SystemSounds.Asterisk.Play();   // a new booking just arrived

                lastPendingCount = count;
            }
            catch
            {
                // A failed check must never interrupt the staff - it simply tries again in 15 seconds.
                // (If the bell never shows a number, run 06_customer_bookings.sql.)
            }
        }

        private void ShowCustomerBookings()
        {
            Form overlay = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                BackColor = Color.Black,
                Opacity = 0.50,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual
            };
            overlay.Size = this.Size;
            overlay.Location = this.Location;
            overlay.Show(this);

            bool changed = false;
            try
            {
                using (frmCustomerBookings dlg = new frmCustomerBookings())
                {
                    dlg.StartPosition = FormStartPosition.CenterParent;
                    dlg.ShowDialog(overlay);
                    changed = dlg.ChangedAnything;
                }
            }
            finally
            {
                overlay.Dispose();
            }

            RefreshNotificationBadge(false);

            // If the Reservations tab is open, refresh it so the new statuses show
            if (changed && pnlDashmain.Controls.Count > 0 && pnlDashmain.Controls[0] is ucReservation)
                LoadView(new ucReservation());
        }

        #endregion

        private void btnSuperAdmin_Click(object sender, EventArgs e)
        {
            ucSuperAdmin staffControl = new ucSuperAdmin();
            staffControl.LoadStaffData();
            LoadView(staffControl);
        }

        private void cmsProfileMenu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {

        }

        private void picProfile_Click(object sender, EventArgs e)
        {
            cmsProfileMenu.Show(picProfile, new Point(0, picProfile.Height));
        }

        private void signOutToolStripMenuItem_Click(object sender, EventArgs e)
        {
            PerformSignOut();
        }
    }
}
