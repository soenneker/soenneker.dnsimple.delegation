using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Soenneker.DNSimple.OpenApiClient;
using Soenneker.DNSimple.OpenApiClient.Item.Registrar.Domains;
using Soenneker.DNSimple.OpenApiClient.Item.Registrar.Domains.Item.Delegation;
using Soenneker.DNSimple.OpenApiClient.Item.Registrar.Domains.Item.Delegation.Vanity;
using Soenneker.DNSimple.OpenApiClient.Models;
using Soenneker.DNSimple.OpenApiClientUtil.Abstract;
using Soenneker.Extensions.Configuration;
using Soenneker.Extensions.Task;
using System.Collections.Generic;
using System;
using System.Threading;
using System.Threading.Tasks;
using Soenneker.Extensions.ValueTask;

///<inheritdoc cref="IDNSimpleDelegationUtil"/>
public sealed class DNSimpleDelegationUtil : IDNSimpleDelegationUtil
{
    private readonly IDNSimpleOpenApiClientUtil _clientUtil;
    private readonly int _accountId;
    private volatile Tuple<DNSimpleOpenApiClient, DomainsRequestBuilder>? _registrarDomains;

    public DNSimpleDelegationUtil(IDNSimpleOpenApiClientUtil clientUtil, IConfiguration configuration, ILogger<DNSimpleDelegationUtil> logger)
    {
        _clientUtil = clientUtil;
        string accountId = configuration.GetStringStrict("DNSimple:AccountId");
        _accountId = int.TryParse(accountId, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int id)
            ? id
            : (int)new System.ComponentModel.Int32Converter().ConvertFromInvariantString(accountId)!;
    }

    public async ValueTask<List<string>?> ListNameServers(string domain, CancellationToken cancellationToken = default)
    {
        DNSimpleOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();
        GetDomainDelegation200Response? response = await GetRegistrarDomains(client)[domain].Delegation.GetAsync(cancellationToken: cancellationToken).NoSync();
        return response?.Data;
    }

    public async ValueTask<List<string>?> ChangeNameServers(string domain, List<string> nameServers, CancellationToken cancellationToken = default)
    {
        DNSimpleOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();
        ChangeDomainDelegation200Response? response = await GetRegistrarDomains(client)[domain]
                                                   .Delegation.PutAsync(nameServers, cancellationToken: cancellationToken)
                                                   .NoSync();
        return response?.Data;
    }

    public async ValueTask<List<NameServer>?> DelegateToVanityNameServers(string domain, List<string> nameServers,
        CancellationToken cancellationToken = default)
    {
        DNSimpleOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();
        ChangeDomainDelegationToVanity200Response? response = await GetRegistrarDomains(client)[domain]
                                            .Delegation.Vanity.PutAsync(nameServers, cancellationToken: cancellationToken)
                                            .NoSync();
        return response?.Data;
    }

    public async ValueTask<bool> DedelegateFromVanityNameServers(string domain, CancellationToken cancellationToken = default)
    {
        DNSimpleOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();
        await GetRegistrarDomains(client)[domain].Delegation.Vanity.DeleteAsync(cancellationToken: cancellationToken).NoSync();
        return true;
    }

    // Cache only the parent. Each request needs its own mutable path parameters.
    private DomainsRequestBuilder GetRegistrarDomains(DNSimpleOpenApiClient client)
    {
        var cached = _registrarDomains;
        if (cached is not null && ReferenceEquals(cached.Item1, client))
            return cached.Item2;

        var builder = client[_accountId].Registrar.Domains;
        _registrarDomains = Tuple.Create(client, builder);
        return builder;
    }
}
