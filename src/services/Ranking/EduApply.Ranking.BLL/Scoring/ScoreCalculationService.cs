namespace EduApply.Ranking.BLL.Scoring;
public sealed class ScoreCalculationService(IScoreStrategyResolver resolver) : IScoreCalculationService
{
    public FormulaValidationResult Validate(ScoreFormulaDefinition formula)
    {
        if(formula is null) return new(false,null,null,"",[new("formula_required","formula","A structured formula is required.")]);
        var errors=Schema(formula);var strategy=resolver.Resolve(formula.StrategyKey,formula.StrategyVersion);
        if(strategy is null) errors.Add(new("unsupported_strategy","formula.strategyKey","The configured strategy key/version is not supported."));
        if(errors.Count>0) return new(false,null,null,"",errors);
        errors.AddRange(strategy!.ValidateConfiguration(formula));
        if(errors.Count>0) return new(false,null,null,"",errors);
        var maximum=strategy.MaximumUnroundedScore(formula);var expected=ScoreRoundingPolicy.Apply(maximum,formula.DecimalPlaces,formula.RoundingMode);
        if(expected!=formula.MaximumScore) errors.Add(new("maximum_score_mismatch","formula.maximumScore","Configured maximum must equal the canonical theoretical maximum: "+ScoreRoundingPolicy.Number(expected)+"."));
        return new(errors.Count==0,maximum,expected,strategy.Describe(formula),errors);
    }
    public ScoreCalculationResult Calculate(ScoreCalculationRequest request,CancellationToken ct=default)
    {
        ct.ThrowIfCancellationRequested();
        var f=request?.Formula??new();var ctx=request?.Context??new();var validation=Validate(f);
        if(!validation.IsValid) return Result(f,ctx,validation.HumanReadableFormula,null,null,[],validation.Issues);
        var inputIssues=Inputs(f,ctx);
        if(inputIssues.Count>0) return Result(f,ctx,validation.HumanReadableFormula,null,null,[],inputIssues);
        var frozen=f with {Components=f.Components.OrderBy(x=>x.Sequence).ToArray()};
        var evaluated=resolver.Resolve(f.StrategyKey,f.StrategyVersion)!.Calculate(new ValidatedScoreFormula(frozen),ctx);
        var issues=evaluated.EligibilityIssues.ToList();
        if(ctx.Eligibility is {} e && ctx.Results.Single(x=>x.SubjectId==e.SubjectId).Score<e.MinimumRequiredScore)
            issues.Add(new("class_minimum_not_met","results","The class minimum admission result was not met.",e.SubjectId,"Eligibility"));
        var total=ScoreRoundingPolicy.Apply(evaluated.UnroundedTotal,f.DecimalPlaces,f.RoundingMode);
        if(total<0||total>f.MaximumScore) return Result(f,ctx,validation.HumanReadableFormula,null,null,[],[new("score_out_of_bounds","formula","Calculated score is outside the validated maximum.")]);
        return Result(f,ctx,validation.HumanReadableFormula,evaluated.UnroundedTotal,total,evaluated.Components,issues);
    }
    private static ScoreCalculationResult Result(ScoreFormulaDefinition f,CandidateScoreContext c,string text,decimal? raw,decimal? total,IReadOnlyList<ScoreComponentBreakdown> components,IReadOnlyList<ScoreIssue> issues)=>
        new(c.ApplicationId,c.ApplicationRevision,c.SubmissionRevision,c.ClassId,f.FormulaId,f.DefinitionId,f.Version,f.StrategyKey,f.StrategyVersion,ScoreRoundingPolicy.Version,f.DecimalPlaces,f.RoundingMode,text,
            total.HasValue&&!issues.Any(x=>x.Kind=="Validation"),total.HasValue&&issues.Count==0,raw,total,f.MaximumScore,components,issues);
    private static List<ScoreIssue> Schema(ScoreFormulaDefinition f)
    {
        var errors=new List<ScoreIssue>();void Add(string code,string field,string message)=>errors.Add(new(code,field,message));
        if(string.IsNullOrWhiteSpace(f.Name)||f.Name.Length>150||f.Version<=0||f.FormulaId is <=0||f.DefinitionId==Guid.Empty) Add("invalid_formula_identity","formula","Use a bounded name and positive version/optional persisted identifiers.");
        if(string.IsNullOrWhiteSpace(f.StrategyKey)||f.StrategyKey.Length>50||string.IsNullOrWhiteSpace(f.StrategyVersion)||f.StrategyVersion.Length>20) Add("invalid_strategy_identity","formula.strategyKey","Use a bounded strategy key/version.");
        if(f.PolicyVersion!=ScoreRoundingPolicy.Version) Add("unsupported_rounding_policy","formula.policyVersion","The configured numeric policy version is unsupported.");
        if(f.MaximumScore is <=0 or >1000000||decimal.Round(f.MaximumScore,4)!=f.MaximumScore||!ScoreRoundingPolicy.Valid(f.DecimalPlaces,f.RoundingMode)) Add("invalid_score_policy","formula","Use a positive maximum up to 1000000, at most four input places, 0–4 output places and ToEven/AwayFromZero.");
        if(f.Components is null||f.Components.Count is <1 or >32||f.Components.Any(x=>x is null)) {Add("invalid_components","formula.components","Provide 1–32 nonnull components.");return errors;}
        if(f.Components.Select(x=>x.SubjectId).Distinct().Count()!=f.Components.Count||!f.Components.OrderBy(x=>x.Sequence).Select(x=>x.Sequence).SequenceEqual(Enumerable.Range(1,f.Components.Count))) Add("duplicate_components","formula.components","Use distinct subjects and contiguous unique component sequences from 1.");
        if(!f.Components.Any(x=>x.IsRequired)) Add("required_component_needed","formula.components","At least one component must be mandatory.");
        foreach(var c in f.Components)
        {
            if(c.SubjectId<=0||string.IsNullOrWhiteSpace(c.SubjectCode)||c.SubjectCode.Length>32||string.IsNullOrWhiteSpace(c.SubjectName)||c.SubjectName.Length>100||c.ResultType is not ("ExamScore" or "Grade")) Add("unsupported_component","formula.components","Use configured exam or grade subjects with bounded identifiers/names.");
            if(c.MinimumScore<0||c.MaximumScore>1000||c.MinimumScore>=c.MaximumScore||decimal.Round(c.MinimumScore,4)!=c.MinimumScore||decimal.Round(c.MaximumScore,4)!=c.MaximumScore) Add("invalid_subject_scale","formula.components","Subject scales must be increasing within 0..1000 with four-place precision.");
            if(c.Coefficient is <=0 or >100||decimal.Round(c.Coefficient,4)!=c.Coefficient) Add("invalid_coefficient","formula.components","Coefficients must be positive, no greater than 100, with at most four decimal places.");
        }
        return errors;
    }
    private static List<ScoreIssue> Inputs(ScoreFormulaDefinition f,CandidateScoreContext ctx)
    {
        var errors=new List<ScoreIssue>();
        if(ctx.ApplicationId is <=0||ctx.ApplicationRevision is <=0||ctx.SubmissionRevision is <=0||ctx.ClassId is <=0) errors.Add(new("invalid_context","context","Provided application/class/revision identifiers must be positive."));
        if(ctx.Results is null||ctx.Results.Count>3300||ctx.Results.Any(x=>x is null)) return [new("invalid_results","context.results","Provide bounded nonnull score inputs.")];
        if(ctx.Results.Select(x=>x.SubjectId).Distinct().Count()!=ctx.Results.Count) return [new("duplicate_results","context.results","Each subject may appear once.")];
        var eligibility=ctx.Eligibility;
        if(eligibility is not null&&(eligibility.SubjectId<=0||string.IsNullOrWhiteSpace(eligibility.SubjectCode)||eligibility.SubjectCode.Length>32||eligibility.MinimumScore<0||eligibility.MaximumScore>1000||eligibility.MinimumScore>=eligibility.MaximumScore||eligibility.MinimumRequiredScore<eligibility.MinimumScore||eligibility.MinimumRequiredScore>eligibility.MaximumScore||new[]{eligibility.MinimumScore,eligibility.MaximumScore,eligibility.MinimumRequiredScore}.Any(x=>decimal.Round(x,4)!=x))) errors.Add(new("invalid_eligibility","context.eligibility","Use a configured threshold within a valid subject scale."));
        foreach(var component in f.Components.Where(c=>c.IsRequired))
            if(!ctx.Results.Any(x=>x.SubjectId==component.SubjectId)) errors.Add(new("required_result_missing","context.results","A mandatory score is missing.",component.SubjectId));
        if(eligibility is not null&&!ctx.Results.Any(x=>x.SubjectId==eligibility.SubjectId)) errors.Add(new("eligibility_result_missing","context.results","The class eligibility result is missing.",eligibility.SubjectId));
        foreach(var input in ctx.Results)
        {
            var c=f.Components.SingleOrDefault(x=>x.SubjectId==input.SubjectId);
            if(c is null && input.SubjectId!=eligibility?.SubjectId) {errors.Add(new("unsupported_result","context.results","The result is not used by this formula/class.",input.SubjectId));continue;}
            var min=c?.MinimumScore??eligibility!.MinimumScore;var max=c?.MaximumScore??eligibility!.MaximumScore;
            if(input.Score<min||input.Score>max||decimal.Round(input.Score,4)!=input.Score) errors.Add(new("invalid_result","context.results","Use a result on its configured scale with at most four decimal places.",input.SubjectId));
            if(c is not null&&eligibility?.SubjectId==c.SubjectId&&(eligibility.MinimumScore!=c.MinimumScore||eligibility.MaximumScore!=c.MaximumScore)) errors.Add(new("inconsistent_eligibility_scale","context.eligibility","Eligibility and formula must use the same subject scale.",input.SubjectId));
        }
        return errors;
    }
}
