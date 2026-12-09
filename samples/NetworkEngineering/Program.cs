using BigDataCloud;

var client = BigDataCloudClient.FromEnvironment();

var full = await client.NetworkEngineering.GetAsnInfoFullAsync(ExampleValues.Asn, peersCap: 5);
Console.WriteLine($"{full.Organisation}; upstream: {full.TotalReceivingFrom}");

var upstream = await client.NetworkEngineering.GetReceivingFromAsync(ExampleValues.Asn, batchSize: 5);
Console.WriteLine($"Receiving from: {upstream.ReceivingFrom?.Count}");

var downstream = await client.NetworkEngineering.GetTransitToAsync(ExampleValues.Asn, batchSize: 5);
Console.WriteLine($"Transit to: {downstream.TransitTo?.Count}");

var ranks = await client.NetworkEngineering.GetAsnRankListAsync(batchSize: 5);
Console.WriteLine($"Rank page: {ranks.Asns?.Count}");

var prefixes = await client.NetworkEngineering.GetBgpPrefixesAsync(ExampleValues.Asn, ipv4: true, batchSize: 5, bogonsOnly: false);
Console.WriteLine($"Prefixes: {prefixes.Prefixes?.Count}");

var stats = await client.NetworkEngineering.GetAddressSpaceStatsIpv4Async();
Console.WriteLine($"Announced v4: {stats.TotalAnnounced}");

var cidr = await client.NetworkEngineering.GetNetworksByCidrAsync(ExampleValues.Cidr, depthLimit: 1);
Console.WriteLine($"CIDR parent: {cidr.Parent}");

var tor = await client.NetworkEngineering.GetTorExitNodesAsync(batchSize: 5);
Console.WriteLine($"Tor nodes: {tor.Nodes?.Count}");
