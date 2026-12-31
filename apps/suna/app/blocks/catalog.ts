export const blocks = [
  ["Analytics", "dashboard", "Dashboard", "Track revenue, orders and customers over a selected period."],
  ["Analytics", "analytics", "Traffic analytics", "Compare traffic sources and explore their weekly totals."],
  ["Account", "login", "Login", "Try a sign-in form with sample credentials. No session is created."],
  ["Account", "register", "Register", "Validate a sample registration without creating an account."],
  ["Account", "recovery", "Forgot password", "Preview a password reset request without sending email."],
  ["Account", "reset-password", "Reset password", "Compare two sample passwords and check the confirmation state."],
  ["Account", "two-factor", "Two-factor authentication", "Try a six-digit verification form with a sample code."],
  ["Account", "profile", "Profile", "Edit profile details and review the saved values."],
  ["Account", "settings", "Settings", "Change notification preferences and save or undo your edits."],
  ["Account", "account-security", "Account security", "Manage sign-in alerts and review sample devices."],
  ["Billing", "pricing", "Pricing", "Compare monthly and annual plans."],
  ["Billing", "subscription", "Subscription", "Review storage usage and try a plan change."],
  ["Billing", "billing-details", "Billing details", "Edit the company and US address on a sample billing profile."],
  ["Billing", "checkout", "Checkout", "Adjust an order and simulate payment using sample methods."],
  ["Billing", "invoice", "Invoice", "Review line items and print a sample invoice."],
  ["Billing", "transactions", "Transaction history", "Search incoming and outgoing transactions."],
  ["Application", "sidebar", "Sidebar", "Switch between workspace views with a compact navigation menu."],
  ["Application", "shell", "Application shell", "Manage tasks across projects and track progress."],
  ["Application", "onboarding", "Onboarding", "Set up a workspace in three steps."],
  ["Workspace", "team-management", "Team management", "Search the team directory and change member roles."],
  ["Workspace", "invite-members", "Invite members", "Prepare and remove invitations without sending email."],
  ["Marketing", "landing", "Landing page", "Introduce a product with a chart and an interactive weekly summary."],
  ["Marketing", "contact", "Contact form", "Try a contact form with a character limit and a confirmation state."],
  ["Feedback", "error-pages", "Error pages", "Switch between 404 and 500 pages and preview their recovery actions."],
].map(([group, id, title, summary]) => ({ group, id, title, summary, href: "/blocks/" + id }));

export const introduction = { title: "Introduction", href: "/blocks" };
export const blockGroups = [
  ...Array.from(new Set(blocks.map(b => b.group)), title =>
    ({ title, items: blocks.filter(b => b.group === title) })),
];
