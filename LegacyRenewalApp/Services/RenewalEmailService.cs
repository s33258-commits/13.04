namespace LegacyRenewalApp
{
    public class RenewalEmailService : IRenewalEmailService
    {
        private readonly IBillingGateway _billingGateway;

        public RenewalEmailService(IBillingGateway billingGateway)
        {
            _billingGateway = billingGateway;
        }

        public void SendRenewalInvoiceEmail(Customer customer, RenewalInvoice invoice, string normalizedPlanCode)
        {
            if (string.IsNullOrWhiteSpace(customer.Email))
            {
                return;
            }

            string subject = "Subscription renewal invoice";
            string body =
                $"Hello {customer.FullName}, your renewal for plan {normalizedPlanCode} " +
                $"has been prepared. Final amount: {invoice.FinalAmount:F2}.";

            _billingGateway.SendEmail(customer.Email, subject, body);
        }
    }
}