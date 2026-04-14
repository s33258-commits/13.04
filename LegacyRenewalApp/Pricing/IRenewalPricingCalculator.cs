namespace LegacyRenewalApp
{
    public interface IRenewalPricingCalculator
    {
        PricingResult Calculate(
            Customer customer,
            SubscriptionPlan plan,
            string normalizedPlanCode,
            string normalizedPaymentMethod,
            int seatCount,
            bool includePremiumSupport,
            bool useLoyaltyPoints);
    }
}