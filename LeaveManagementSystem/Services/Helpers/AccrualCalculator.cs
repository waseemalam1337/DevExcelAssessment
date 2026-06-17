using DataModel.TableModels;

namespace Services.Helpers;

public static class AccrualCalculator
{
    /// <summary>
    /// Calculates accrued leave days based on hire date and monthly accrual rate.
    /// Result is capped at the leave type's default annual entitlement.
    /// </summary>
    public static decimal CalculateAccruedDays(Employee employee, LeaveType leaveType, DateTime asOfDate)
    {
        if (!leaveType.IsAccrued || leaveType.AccrualRatePerMonth <= 0)
        {
            return leaveType.DefaultDays;
        }

        var hireDate = employee.HireDate.Date;
        var asOf = asOfDate.Date;

        if (asOf < hireDate)
        {
            return 0;
        }

        var monthsWorked = ((asOf.Year - hireDate.Year) * 12) + asOf.Month - hireDate.Month;
        if (asOf.Day < hireDate.Day)
        {
            monthsWorked--;
        }

        monthsWorked = Math.Max(0, monthsWorked);

        decimal accrued;
        if (monthsWorked == 0)
        {
            // First month of employment: credit one full monthly accrual.
            accrued = leaveType.AccrualRatePerMonth;
        }
        else
        {
            accrued = monthsWorked * leaveType.AccrualRatePerMonth;
        }

        return Math.Min(Math.Round(accrued, 2), leaveType.DefaultDays);
    }
}
