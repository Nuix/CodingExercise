package com.nuix.investmentperformance.api;

import org.junit.jupiter.api.DisplayName;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.autoconfigure.web.servlet.AutoConfigureMockMvc;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.boot.test.context.TestConfiguration;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Import;
import org.springframework.context.annotation.Primary;
import org.springframework.test.web.servlet.MockMvc;

import java.time.Clock;
import java.time.Instant;
import java.time.ZoneOffset;

import static org.hamcrest.Matchers.hasSize;
import static org.hamcrest.Matchers.not;
import static org.hamcrest.Matchers.containsString;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.get;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.post;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.header;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.jsonPath;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

/**
 * End-to-end tests through the real web layer, service, repository and seeded in-memory database.
 * The clock is fixed to 2026-12-03 so the expected values never drift.
 */
@SpringBootTest
@AutoConfigureMockMvc
@Import(InvestmentApiTest.FixedClockConfig.class)
class InvestmentApiTest {

    @TestConfiguration
    static class FixedClockConfig {
        @Bean
        @Primary
        Clock fixedClock() {
            return Clock.fixed(Instant.parse("2026-12-03T12:00:00Z"), ZoneOffset.UTC);
        }
    }

    @Autowired
    private MockMvc mvc;

    @Test
    @DisplayName("GET list returns id and name of the user's current investments, excluding sold ones")
    void listsCurrentInvestments() throws Exception {
        mvc.perform(get("/api/v1/users/1/investments"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$", hasSize(3)))
                .andExpect(jsonPath("$[0].id").value(1))
                .andExpect(jsonPath("$[0].name").value("ACME Corp"))
                .andExpect(jsonPath("$[1].id").value(2))
                .andExpect(jsonPath("$[2].id").value(3))
                .andExpect(jsonPath("$[0].shares").doesNotExist());
    }

    @Test
    void listIsEmptyForUserWithNoInvestments() throws Exception {
        mvc.perform(get("/api/v1/users/999/investments"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$", hasSize(0)));
    }

    @Test
    @DisplayName("stock with two purchases: weighted-average cost basis, long term gain")
    void stockDetails() throws Exception {
        mvc.perform(get("/api/v1/users/1/investments/1"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.id").value(1))
                .andExpect(jsonPath("$.name").value("ACME Corp"))
                .andExpect(jsonPath("$.shares").value(15))
                .andExpect(jsonPath("$.costBasisPerShare").value(106.6667))
                .andExpect(jsonPath("$.currentPrice").value(130.0))
                .andExpect(jsonPath("$.currentValue").value(1950.0))
                .andExpect(jsonPath("$.term").value("Long"))
                .andExpect(jsonPath("$.totalGainLoss").value(350.0));
    }

    @Test
    void bondDetailsAreShortTerm() throws Exception {
        mvc.perform(get("/api/v1/users/1/investments/2"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.shares").value(20))
                .andExpect(jsonPath("$.costBasisPerShare").value(98.5))
                .andExpect(jsonPath("$.currentValue").value(2025.0))
                .andExpect(jsonPath("$.term").value("Short"))
                .andExpect(jsonPath("$.totalGainLoss").value(55.0));
    }

    @Test
    void mutualFundSupportsFractionalShares() throws Exception {
        mvc.perform(get("/api/v1/users/1/investments/3"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.shares").value(12.3456))
                .andExpect(jsonPath("$.currentValue").value(601.85))
                .andExpect(jsonPath("$.term").value("Long"))
                .andExpect(jsonPath("$.totalGainLoss").value(45.06));
    }

    @Test
    void lossIsReportedAsNegative() throws Exception {
        mvc.perform(get("/api/v1/users/2/investments/5"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.totalGainLoss").value(-20.8))
                .andExpect(jsonPath("$.term").value("Short"));
    }

    @Test
    void anotherUsersInvestmentIsNotFound() throws Exception {
        mvc.perform(get("/api/v1/users/2/investments/1"))
                .andExpect(status().isNotFound())
                .andExpect(jsonPath("$.status").value(404))
                .andExpect(jsonPath("$.title").value("Not Found"))
                .andExpect(jsonPath("$.path").value("/api/v1/users/2/investments/1"));
    }

    @Test
    void fullySoldInvestmentIsNotFound() throws Exception {
        mvc.perform(get("/api/v1/users/1/investments/4"))
                .andExpect(status().isNotFound());
    }

    @Test
    void unknownInvestmentIsNotFound() throws Exception {
        mvc.perform(get("/api/v1/users/1/investments/12345"))
                .andExpect(status().isNotFound());
    }

    @Test
    void unavailablePriceIsServiceUnavailable() throws Exception {
        mvc.perform(get("/api/v1/users/2/investments/6"))
                .andExpect(status().isServiceUnavailable())
                .andExpect(jsonPath("$.status").value(503))
                .andExpect(jsonPath("$.detail").value(not(containsString("DLST"))));
    }

    @Test
    void nonNumericIdIsBadRequest() throws Exception {
        mvc.perform(get("/api/v1/users/abc/investments"))
                .andExpect(status().isBadRequest())
                .andExpect(jsonPath("$.status").value(400));
    }

    @Test
    void zeroOrNegativeIdIsBadRequest() throws Exception {
        mvc.perform(get("/api/v1/users/0/investments"))
                .andExpect(status().isBadRequest());
        mvc.perform(get("/api/v1/users/1/investments/-5"))
                .andExpect(status().isBadRequest());
    }

    @Test
    void unknownPathIsNotFoundWithErrorBody() throws Exception {
        mvc.perform(get("/api/v1/nothing-here"))
                .andExpect(status().isNotFound())
                .andExpect(jsonPath("$.status").value(404));
    }

    @Test
    void unsupportedMethodIsRejected() throws Exception {
        mvc.perform(post("/api/v1/users/1/investments"))
                .andExpect(status().isMethodNotAllowed())
                .andExpect(jsonPath("$.status").value(405));
    }

    @Test
    void everyResponseCarriesARequestId() throws Exception {
        mvc.perform(get("/api/v1/users/1/investments"))
                .andExpect(header().exists("X-Request-Id"));
    }
}
