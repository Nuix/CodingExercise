package com.nuix.investmentperformance.dto;

import java.math.BigDecimal;

/** The performance details of one investment, as returned by the API. */
public record InvestmentDetails(
        long id,
        String name,
        BigDecimal shares,
        BigDecimal costBasisPerShare,
        BigDecimal currentPrice,
        BigDecimal currentValue,
        String term,
        BigDecimal totalGainLoss) {
}
