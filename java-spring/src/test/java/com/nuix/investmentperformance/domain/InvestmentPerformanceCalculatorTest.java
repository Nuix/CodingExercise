package com.nuix.investmentperformance.domain;

import org.junit.jupiter.api.DisplayName;
import org.junit.jupiter.api.Nested;
import org.junit.jupiter.api.Test;

import java.math.BigDecimal;
import java.time.LocalDate;
import java.util.List;

import static org.assertj.core.api.Assertions.assertThat;
import static org.assertj.core.api.Assertions.assertThatThrownBy;

class InvestmentPerformanceCalculatorTest {

    private static final LocalDate TODAY = LocalDate.of(2026, 12, 3);

    private final InvestmentPerformanceCalculator calculator = new InvestmentPerformanceCalculator();

    private static Purchase purchase(String shares, String price, LocalDate date) {
        return new Purchase(new BigDecimal(shares), new BigDecimal(price), date);
    }

    @Nested
    @DisplayName("gain and loss")
    class GainAndLoss {

        @Test
        void singlePurchaseWithGain() {
            PerformanceResult result = calculator.calculate(
                    List.of(purchase("10", "100.00", LocalDate.of(2025, 1, 15))), new BigDecimal("130.00"), TODAY);

            assertThat(result.shares()).isEqualByComparingTo("10");
            assertThat(result.costBasisPerShare()).isEqualByComparingTo("100.0000");
            assertThat(result.currentPrice()).isEqualByComparingTo("130.0000");
            assertThat(result.currentValue()).isEqualByComparingTo("1300.00");
            assertThat(result.totalGainLoss()).isEqualByComparingTo("300.00");
        }

        @Test
        void singlePurchaseWithLossIsNegative() {
            PerformanceResult result = calculator.calculate(
                    List.of(purchase("8", "55.00", LocalDate.of(2026, 1, 10))), new BigDecimal("52.40"), TODAY);

            assertThat(result.currentValue()).isEqualByComparingTo("419.20");
            assertThat(result.totalGainLoss()).isEqualByComparingTo("-20.80");
        }

        @Test
        void breakEvenIsZero() {
            PerformanceResult result = calculator.calculate(
                    List.of(purchase("5", "20.00", LocalDate.of(2026, 5, 1))), new BigDecimal("20.00"), TODAY);

            assertThat(result.totalGainLoss()).isEqualByComparingTo("0.00");
        }
    }

    @Nested
    @DisplayName("several purchases of the same investment")
    class MultiplePurchases {

        private final List<Purchase> purchases = List.of(
                purchase("10", "100.00", LocalDate.of(2025, 1, 15)),
                purchase("5", "120.00", LocalDate.of(2026, 3, 1)));

        @Test
        void costBasisIsTheWeightedAverage() {
            PerformanceResult result = calculator.calculate(purchases, new BigDecimal("130.00"), TODAY);

            // (10 x 100 + 5 x 120) / 15 = 1600 / 15
            assertThat(result.shares()).isEqualByComparingTo("15");
            assertThat(result.costBasisPerShare()).isEqualByComparingTo("106.6667");
        }

        @Test
        void gainIsMeasuredAgainstWhatWasActuallyPaid() {
            PerformanceResult result = calculator.calculate(purchases, new BigDecimal("130.00"), TODAY);

            assertThat(result.currentValue()).isEqualByComparingTo("1950.00");
            assertThat(result.totalGainLoss()).isEqualByComparingTo("350.00");
        }

        @Test
        void termComesFromTheEarliestPurchase() {
            PerformanceResult result = calculator.calculate(purchases, new BigDecimal("130.00"), TODAY);

            assertThat(result.term()).isEqualTo(Term.LONG);
        }

        @Test
        void orderOfPurchasesDoesNotMatter() {
            PerformanceResult result = calculator.calculate(
                    List.of(purchases.get(1), purchases.get(0)), new BigDecimal("130.00"), TODAY);

            assertThat(result.term()).isEqualTo(Term.LONG);
            assertThat(result.costBasisPerShare()).isEqualByComparingTo("106.6667");
        }
    }

    @Nested
    @DisplayName("term")
    class TermRules {

        private Term termForPurchaseOn(LocalDate purchaseDate, LocalDate today) {
            return calculator.calculate(
                    List.of(purchase("1", "10.00", purchaseDate)), new BigDecimal("10.00"), today).term();
        }

        @Test
        void boughtTodayIsShort() {
            assertThat(termForPurchaseOn(TODAY, TODAY)).isEqualTo(Term.SHORT);
        }

        @Test
        void heldExactlyOneYearIsStillShort() {
            assertThat(termForPurchaseOn(LocalDate.of(2025, 12, 3), TODAY)).isEqualTo(Term.SHORT);
        }

        @Test
        void heldOneYearAndOneDayIsLong() {
            assertThat(termForPurchaseOn(LocalDate.of(2025, 12, 2), TODAY)).isEqualTo(Term.LONG);
        }

        @Test
        void heldOneDayShortOfAYearIsShort() {
            assertThat(termForPurchaseOn(LocalDate.of(2025, 12, 4), TODAY)).isEqualTo(Term.SHORT);
        }

        @Test
        void leapDayPurchaseBecomesLongAfterTheAnniversary() {
            LocalDate leapDay = LocalDate.of(2024, 2, 29);

            // The anniversary of 29 Feb 2024 is treated as 28 Feb 2025.
            assertThat(termForPurchaseOn(leapDay, LocalDate.of(2025, 2, 28))).isEqualTo(Term.SHORT);
            assertThat(termForPurchaseOn(leapDay, LocalDate.of(2025, 3, 1))).isEqualTo(Term.LONG);
        }
    }

    @Nested
    @DisplayName("precision and rounding")
    class Precision {

        @Test
        void fractionalSharesAreSupported() {
            PerformanceResult result = calculator.calculate(
                    List.of(purchase("12.3456", "45.10", LocalDate.of(2025, 8, 20))), new BigDecimal("48.75"), TODAY);

            assertThat(result.shares()).isEqualByComparingTo("12.3456");
            // 12.3456 x 48.75 = 601.848 and 12.3456 x 45.10 = 556.78656
            assertThat(result.currentValue()).isEqualByComparingTo("601.85");
            assertThat(result.totalGainLoss()).isEqualByComparingTo("45.06");
        }

        @Test
        void roundsHalfUpAtTheOutputOnly() {
            // value = 1 x 1.005 = 1.005 and paid = 1.00, so the unrounded gain is 0.005 and rounds up to 0.01.
            PerformanceResult result = calculator.calculate(
                    List.of(purchase("1", "1.00", LocalDate.of(2026, 1, 1))), new BigDecimal("1.005"), TODAY);

            assertThat(result.currentValue()).isEqualByComparingTo("1.01");
            assertThat(result.totalGainLoss()).isEqualByComparingTo("0.01");
        }

        @Test
        void sharesAreReturnedWithoutTrailingZeros() {
            PerformanceResult result = calculator.calculate(
                    List.of(purchase("15.000000", "10.00", LocalDate.of(2026, 1, 1))), new BigDecimal("10.00"), TODAY);

            assertThat(result.shares().toPlainString()).isEqualTo("15");
        }

        @Test
        void hugeWholeSharesDoNotUseExponentNotation() {
            PerformanceResult result = calculator.calculate(
                    List.of(purchase("1000", "1.00", LocalDate.of(2026, 1, 1))), new BigDecimal("1.00"), TODAY);

            assertThat(result.shares().toPlainString()).isEqualTo("1000");
            assertThat(result.shares().scale()).isGreaterThanOrEqualTo(0);
        }
    }

    @Nested
    @DisplayName("invalid input")
    class InvalidInput {

        @Test
        void noPurchasesIsRejected() {
            assertThatThrownBy(() -> calculator.calculate(List.of(), BigDecimal.TEN, TODAY))
                    .isInstanceOf(IllegalArgumentException.class);
        }

        @Test
        void negativeCurrentPriceIsRejected() {
            List<Purchase> purchases = List.of(purchase("1", "10.00", TODAY));

            assertThatThrownBy(() -> calculator.calculate(purchases, new BigDecimal("-1"), TODAY))
                    .isInstanceOf(IllegalArgumentException.class);
        }

        @Test
        void zeroSharePurchaseIsRejected() {
            List<Purchase> purchases = List.of(purchase("0", "10.00", TODAY));

            assertThatThrownBy(() -> calculator.calculate(purchases, BigDecimal.TEN, TODAY))
                    .isInstanceOf(IllegalArgumentException.class);
        }
    }
}
