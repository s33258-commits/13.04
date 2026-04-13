using System;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        private readonly CustomerRepository _customerRepository;
        private readonly SubscriptionPlanRepository _planRepository;
        private readonly IRenewalRequestValidator _validator;
        private readonly RenewalPricingCalculator _pricingCalculator;
        private readonly RenewalInvoiceFactory _invoiceFactory;
        private readonly IBillingGateway _billingGateway;
        private readonly RenewalEmailService _emailService;

        public SubscriptionRenewalService()
            : this(
                new CustomerRepository(),
                new SubscriptionPlanRepository(),
                new RenewalRequestValidator(),
                new RenewalPricingCalculator(),
                new RenewalInvoiceFactory(),
                new LegacyBillingGatewayAdapter())
        {
        }

        public SubscriptionRenewalService(
            CustomerRepository customerRepository,
            SubscriptionPlanRepository planRepository,
            IRenewalRequestValidator validator,
            RenewalPricingCalculator pricingCalculator,
            RenewalInvoiceFactory invoiceFactory,
            IBillingGateway billingGateway)
        {
            _customerRepository = customerRepository;
            _planRepository = planRepository;
            _validator = validator;
            _pricingCalculator = pricingCalculator;
            _invoiceFactory = invoiceFactory;
            _billingGateway = billingGateway;
            _emailService = new RenewalEmailService(_billingGateway);
        }

        public RenewalInvoice CreateRenewalInvoice(
            int customerId,
            string planCode,
            int seatCount,
            string paymentMethod,
            bool includePremiumSupport,
            bool useLoyaltyPoints)
        {
            _validator.Validate(customerId, planCode, seatCount, paymentMethod);

            string normalizedPlanCode = Normalize(planCode);
            string normalizedPaymentMethod = Normalize(paymentMethod);

            Customer customer = _customerRepository.GetById(customerId);
            SubscriptionPlan plan = _planRepository.GetByCode(normalizedPlanCode);

            EnsureCustomerIsActive(customer);

            PricingResult pricingResult = _pricingCalculator.Calculate(
                customer,
                plan,
                normalizedPlanCode,
                normalizedPaymentMethod,
                seatCount,
                includePremiumSupport,
                useLoyaltyPoints);

            RenewalInvoice invoice = _invoiceFactory.Create(
                customerId,
                customer,
                normalizedPlanCode,
                normalizedPaymentMethod,
                seatCount,
                pricingResult);

            _billingGateway.SaveInvoice(invoice);
            _emailService.SendRenewalInvoiceEmail(customer, invoice, normalizedPlanCode);

            return invoice;
        }

        private static string Normalize(string value)
        {
            return value.Trim().ToUpperInvariant();
        }

        private static void EnsureCustomerIsActive(Customer customer)
        {
            if (!customer.IsActive)
            {
                throw new InvalidOperationException("Inactive customers cannot renew subscriptions");
            }
        }
    }
}