using System;

namespace LegacyRenewalApp
{
    public class RenewalPricingCalculator : IRenewalPricingCalculator
    {
        public PricingResult Calculate(
            Customer customer,
            SubscriptionPlan plan,
            string normalizedPlanCode,
            string normalizedPaymentMethod,
            int seatCount,
            bool includePremiumSupport,
            bool useLoyaltyPoints)
        {
            decimal baseAmount = CalculateBaseAmount(plan, seatCount);

            decimal discountAmount = 0m;
            string notes = string.Empty;

            ApplySegmentDiscount(customer, plan, baseAmount, ref discountAmount, ref notes);
            ApplyYearsDiscount(customer, baseAmount, ref discountAmount, ref notes);
            ApplySeatDiscount(seatCount, baseAmount, ref discountAmount, ref notes);
            ApplyLoyaltyPointsDiscount(customer, useLoyaltyPoints, ref discountAmount, ref notes);

            decimal subtotalAfterDiscount = baseAmount - discountAmount;
            if (subtotalAfterDiscount < 300m)
            {
                subtotalAfterDiscount = 300m;
                notes += "minimum discounted subtotal applied; ";
            }

            decimal supportFee = CalculateSupportFee(normalizedPlanCode, includePremiumSupport, ref notes);
            decimal paymentFee = CalculatePaymentFee(normalizedPaymentMethod, subtotalAfterDiscount, supportFee, ref notes);

            decimal taxRate = GetTaxRate(customer.Country);
            decimal taxBase = subtotalAfterDiscount + supportFee + paymentFee;
            decimal taxAmount = taxBase * taxRate;
            decimal finalAmount = taxBase + taxAmount;

            if (finalAmount < 500m)
            {
                finalAmount = 500m;
                notes += "minimum invoice amount applied; ";
            }

            return new PricingResult
            {
                BaseAmount = baseAmount,
                DiscountAmount = discountAmount,
                SubtotalAfterDiscount = subtotalAfterDiscount,
                SupportFee = supportFee,
                PaymentFee = paymentFee,
                TaxAmount = taxAmount,
                FinalAmount = finalAmount,
                Notes = notes
            };
        }

        private decimal CalculateBaseAmount(SubscriptionPlan plan, int seatCount)
        {
            return (plan.MonthlyPricePerSeat * seatCount * 12m) + plan.SetupFee;
        }

        private void ApplySegmentDiscount(
            Customer customer,
            SubscriptionPlan plan,
            decimal baseAmount,
            ref decimal discountAmount,
            ref string notes)
        {
            if (customer.Segment == "Silver")
            {
                discountAmount += baseAmount * 0.05m;
                notes += "silver discount; ";
            }
            else if (customer.Segment == "Gold")
            {
                discountAmount += baseAmount * 0.10m;
                notes += "gold discount; ";
            }
            else if (customer.Segment == "Platinum")
            {
                discountAmount += baseAmount * 0.15m;
                notes += "platinum discount; ";
            }
            else if (customer.Segment == "Education" && plan.IsEducationEligible)
            {
                discountAmount += baseAmount * 0.20m;
                notes += "education discount; ";
            }
        }

        private void ApplyYearsDiscount(
            Customer customer,
            decimal baseAmount,
            ref decimal discountAmount,
            ref string notes)
        {
            if (customer.YearsWithCompany >= 5)
            {
                discountAmount += baseAmount * 0.07m;
                notes += "long-term loyalty discount; ";
            }
            else if (customer.YearsWithCompany >= 2)
            {
                discountAmount += baseAmount * 0.03m;
                notes += "basic loyalty discount; ";
            }
        }

        private void ApplySeatDiscount(
            int seatCount,
            decimal baseAmount,
            ref decimal discountAmount,
            ref string notes)
        {
            if (seatCount >= 50)
            {
                discountAmount += baseAmount * 0.12m;
                notes += "large team discount; ";
            }
            else if (seatCount >= 20)
            {
                discountAmount += baseAmount * 0.08m;
                notes += "medium team discount; ";
            }
            else if (seatCount >= 10)
            {
                discountAmount += baseAmount * 0.04m;
                notes += "small team discount; ";
            }
        }

        private void ApplyLoyaltyPointsDiscount(
            Customer customer,
            bool useLoyaltyPoints,
            ref decimal discountAmount,
            ref string notes)
        {
            if (useLoyaltyPoints && customer.LoyaltyPoints > 0)
            {
                int pointsToUse = customer.LoyaltyPoints > 200 ? 200 : customer.LoyaltyPoints;
                discountAmount += pointsToUse;
                notes += $"loyalty points used: {pointsToUse}; ";
            }
        }

        private decimal CalculateSupportFee(
            string normalizedPlanCode,
            bool includePremiumSupport,
            ref string notes)
        {
            decimal supportFee = 0m;

            if (includePremiumSupport)
            {
                if (normalizedPlanCode == "START")
                {
                    supportFee = 250m;
                }
                else if (normalizedPlanCode == "PRO")
                {
                    supportFee = 400m;
                }
                else if (normalizedPlanCode == "ENTERPRISE")
                {
                    supportFee = 700m;
                }

                notes += "premium support included; ";
            }

            return supportFee;
        }

        private decimal CalculatePaymentFee(
            string normalizedPaymentMethod,
            decimal subtotalAfterDiscount,
            decimal supportFee,
            ref string notes)
        {
            decimal paymentFee = 0m;
            decimal paymentBase = subtotalAfterDiscount + supportFee;

            if (normalizedPaymentMethod == "CARD")
            {
                paymentFee = paymentBase * 0.02m;
                notes += "card payment fee; ";
            }
            else if (normalizedPaymentMethod == "BANK_TRANSFER")
            {
                paymentFee = paymentBase * 0.01m;
                notes += "bank transfer fee; ";
            }
            else if (normalizedPaymentMethod == "PAYPAL")
            {
                paymentFee = paymentBase * 0.035m;
                notes += "paypal fee; ";
            }
            else if (normalizedPaymentMethod == "INVOICE")
            {
                paymentFee = 0m;
                notes += "invoice payment; ";
            }
            else
            {
                throw new ArgumentException("Unsupported payment method");
            }

            return paymentFee;
        }

        private decimal GetTaxRate(string country)
        {
            decimal taxRate = 0.20m;

            if (country == "Poland")
            {
                taxRate = 0.23m;
            }
            else if (country == "Germany")
            {
                taxRate = 0.19m;
            }
            else if (country == "Czech Republic")
            {
                taxRate = 0.21m;
            }
            else if (country == "Norway")
            {
                taxRate = 0.25m;
            }

            return taxRate;
        }
    }
}