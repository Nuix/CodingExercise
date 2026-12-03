package com.nuix.investmentperformance.pricing;

import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.stereotype.Component;

import java.math.BigDecimal;
import java.util.Map;

/**
 * Fixed-price stand-in for a market-data service. Symbols that are not listed (for example DLST, a
 * delisted security) have no price, which lets the "price unavailable" path be exercised end to end.
 */
@Component
public class StubPriceProvider implements PriceProvider {

    private static final Logger log = LoggerFactory.getLogger(StubPriceProvider.class);

    private static final Map<String, BigDecimal> PRICES = Map.of(
            "ACME", new BigDecimal("130.00"),
            "CNTB", new BigDecimal("101.25"),
            "GEIF", new BigDecimal("48.75"),
            "INIT", new BigDecimal("52.40"));

    @Override
    public BigDecimal getCurrentPrice(String symbol) {
        BigDecimal price = PRICES.get(symbol);
        if (price == null) {
            log.warn("No current price available for symbol {}", symbol);
            throw new PriceUnavailableException(symbol);
        }
        return price;
    }
}
