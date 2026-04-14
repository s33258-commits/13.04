using System;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly ISubscriptionPlanRepository _planRepository;
        private readonly IRenewalRequestValidator _validator;
        private readonly IRenewalPricingCalculator _pricingCalculator;
        private readonly IRenewalInvoiceFactory _invoiceFactory;
        private readonly IBillingGateway _billingGateway;
        private readonly IRenewalEmailService _emailService;

        public SubscriptionRenewalService()
        {
            IBillingGateway billingGateway = new LegacyBillingGatewayAdapter();

            _customerRepository = new CustomerRepository();
            _planRepository = new SubscriptionPlanRepository();
            _validator = new RenewalRequestValidator();
            _pricingCalculator = new RenewalPricingCalculator();
            _invoiceFactory = new RenewalInvoiceFactory();
            _billingGateway = billingGateway;
            _emailService = new RenewalEmailService(billingGateway);
        }

        public SubscriptionRenewalService(
            ICustomerRepository customerRepository,
            ISubscriptionPlanRepository planRepository,
            IRenewalRequestValidator validator,
            IRenewalPricingCalculator pricingCalculator,
            IRenewalInvoiceFactory invoiceFactory,
            IBillingGateway billingGateway,
            IRenewalEmailService emailService)
        {
            _customerRepository = customerRepository;
            _planRepository = planRepository;
            _validator = validator;
            _pricingCalculator = pricingCalculator;
            _invoiceFactory = invoiceFactory;
            _billingGateway = billingGateway;
            _emailService = emailService;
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