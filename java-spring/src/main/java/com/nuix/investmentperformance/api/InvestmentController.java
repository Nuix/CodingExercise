package com.nuix.investmentperformance.api;

import com.nuix.investmentperformance.dto.InvestmentDetails;
import com.nuix.investmentperformance.dto.InvestmentSummary;
import com.nuix.investmentperformance.service.InvestmentService;
import jakarta.validation.constraints.Positive;
import org.springframework.validation.annotation.Validated;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

import java.util.List;

@RestController
@Validated
@RequestMapping("/api/v1/users/{userId}/investments")
public class InvestmentController {

    private final InvestmentService service;

    public InvestmentController(InvestmentService service) {
        this.service = service;
    }

    /** Lists the user's current investments (id and name). */
    @GetMapping
    public List<InvestmentSummary> list(@PathVariable @Positive long userId) {
        return service.listCurrentInvestments(userId);
    }

    /** Returns the performance details of one of the user's investments. */
    @GetMapping("/{investmentId}")
    public InvestmentDetails details(@PathVariable @Positive long userId,
                                     @PathVariable @Positive long investmentId) {
        return service.getInvestmentDetails(userId, investmentId);
    }
}
