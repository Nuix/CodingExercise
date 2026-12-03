package com.nuix.investmentperformance.pricing;

import org.junit.jupiter.api.Test;

import static org.assertj.core.api.Assertions.assertThat;
import static org.assertj.core.api.Assertions.assertThatThrownBy;

class StubPriceProviderTest {

    private final StubPriceProvider provider = new StubPriceProvider();

    @Test
    void returnsThePriceOfAKnownSymbol() {
        assertThat(provider.getCurrentPrice("ACME")).isEqualByComparingTo("130.00");
    }

    @Test
    void unknownSymbolHasNoPrice() {
        assertThatThrownBy(() -> provider.getCurrentPrice("DLST"))
                .isInstanceOf(PriceUnavailableException.class)
                .hasMessageContaining("DLST");
    }
}
