package com.nuix.investmentperformance.domain;

import java.math.BigDecimal;

/**
 * The calculated performance of an investment. All values are already rounded for presentation:
 * per-share prices to 4 decimal places, money amounts to 2.
 */
public record PerformanceResult(
        BigDecimal shares,
        BigDecimal costBasisPerShare,
        BigDecimal currentPrice,
        BigDecimal currentValue,
        Term term,
        BigDecimal totalGainLoss) {
}
