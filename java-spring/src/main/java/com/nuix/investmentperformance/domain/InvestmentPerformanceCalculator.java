package com.nuix.investmentperformance.domain;

import java.math.BigDecimal;
import java.math.MathContext;
import java.math.RoundingMode;
import java.time.LocalDate;
import java.util.Comparator;
import java.util.List;
import java.util.Objects;

/**
 * Pure business logic for investment performance. It has no framework dependencies, and "today" is
 * passed in, so results are fully deterministic and easy to test.
 *
 * <p>Rules:
 * <ul>
 *   <li>shares = sum of shares over all purchases</li>
 *   <li>total paid = sum of (shares x price per share) over all purchases</li>
 *   <li>cost basis per share = total paid / shares (the weighted average when there are several purchases)</li>
 *   <li>current value = shares x current price</li>
 *   <li>total gain/loss = current value - total paid</li>
 *   <li>term = LONG when the earliest purchase is more than one calendar year old, otherwise SHORT</li>
 * </ul>
 *
 * <p>Intermediate values keep full precision; rounding is applied only to the returned values.
 */
public class InvestmentPerformanceCalculator {

    static final int PRICE_SCALE = 4;
    static final int MONEY_SCALE = 2;

    public PerformanceResult calculate(List<Purchase> purchases, BigDecimal currentPrice, LocalDate today) {
        Objects.requireNonNull(purchases, "purchases");
        Objects.requireNonNull(currentPrice, "currentPrice");
        Objects.requireNonNull(today, "today");
        if (purchases.isEmpty()) {
            throw new IllegalArgumentException("At least one purchase is required to calculate performance.");
        }
        if (currentPrice.signum() < 0) {
            throw new IllegalArgumentException("Current price must not be negative.");
        }

        BigDecimal totalShares = BigDecimal.ZERO;
        BigDecimal totalPaid = BigDecimal.ZERO;
        for (Purchase purchase : purchases) {
            if (purchase.getShares().signum() <= 0) {
                throw new IllegalArgumentException("Purchase shares must be greater than zero.");
            }
            if (purchase.getPricePerShare().signum() < 0) {
                throw new IllegalArgumentException("Purchase price must not be negative.");
            }
            totalShares = totalShares.add(purchase.getShares());
            totalPaid = totalPaid.add(purchase.getShares().multiply(purchase.getPricePerShare()));
        }

        BigDecimal costBasisPerShare = totalPaid.divide(totalShares, MathContext.DECIMAL128);
        BigDecimal currentValue = totalShares.multiply(currentPrice);
        BigDecimal totalGainLoss = currentValue.subtract(totalPaid);

        return new PerformanceResult(
                normalizeShares(totalShares),
                round(costBasisPerShare, PRICE_SCALE),
                round(currentPrice, PRICE_SCALE),
                round(currentValue, MONEY_SCALE),
                termFor(purchases, today),
                round(totalGainLoss, MONEY_SCALE));
    }

    /**
     * Owned for one year or less is SHORT; more than one year is LONG. The cut-off is calendar based
     * (earliest purchase date plus one year), so exactly one year is still SHORT and leap days are handled.
     */
    private static Term termFor(List<Purchase> purchases, LocalDate today) {
        LocalDate earliest = purchases.stream()
                .map(Purchase::getPurchaseDate)
                .min(Comparator.naturalOrder())
                .orElseThrow();
        return earliest.plusYears(1).isBefore(today) ? Term.LONG : Term.SHORT;
    }

    private static BigDecimal round(BigDecimal value, int scale) {
        return value.setScale(scale, RoundingMode.HALF_UP);
    }

    /** Drops insignificant trailing zeros (15.000000 becomes 15) without switching to exponent notation. */
    private static BigDecimal normalizeShares(BigDecimal shares) {
        BigDecimal stripped = shares.stripTrailingZeros();
        return stripped.scale() < 0 ? stripped.setScale(0) : stripped;
    }
}
