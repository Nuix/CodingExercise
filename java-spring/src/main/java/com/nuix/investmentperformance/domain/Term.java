package com.nuix.investmentperformance.domain;

/**
 * How long an investment has been owned.
 * Held for one year or less is {@link #SHORT}; held for more than one year is {@link #LONG}.
 */
public enum Term {
    SHORT("Short"),
    LONG("Long");

    private final String label;

    Term(String label) {
        this.label = label;
    }

    /** The label used in API responses. */
    public String label() {
        return label;
    }
}
