package com.nuix.investmentperformance.pricing;

/** Thrown when the current price of a security cannot be obtained. */
public class PriceUnavailableException extends RuntimeException {

    public PriceUnavailableException(String symbol) {
        super("The current price for '" + symbol + "' is not available.");
    }
}
