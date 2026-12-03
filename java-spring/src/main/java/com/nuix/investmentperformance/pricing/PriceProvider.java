package com.nuix.investmentperformance.pricing;

import java.math.BigDecimal;

/**
 * Source of current market prices. In production this would call a market-data service;
 * this exercise ships a stub implementation.
 */
public interface PriceProvider {

    /**
     * @param symbol the security's ticker symbol
     * @return the current price of one share
     * @throws PriceUnavailableException if no current price can be obtained for the symbol
     */
    BigDecimal getCurrentPrice(String symbol);
}
