package com.nuix.investmentperformance.service;

/** Thrown when an investment does not exist, belongs to another user, or has been fully sold. */
public class InvestmentNotFoundException extends RuntimeException {

    public InvestmentNotFoundException(long userId, long investmentId) {
        super("Investment " + investmentId + " was not found for user " + userId + ".");
    }
}
